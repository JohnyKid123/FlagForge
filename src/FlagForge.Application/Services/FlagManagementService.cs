using System.Text.Json;
using FlagForge.Application.Abstractions;
using FlagForge.Application.Contracts;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;
using FlagForge.Domain.Exceptions;
using FlagForge.Domain.Validation;

namespace FlagForge.Application.Services;

public sealed class FlagManagementService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IFlagRepository _flags;
    private readonly IAuditRepository _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFlagCache _cache;
    private readonly IFlagChangeBroadcaster _broadcaster;
    private readonly IClock _clock;
    private readonly IMetricsCollector _metrics;

    public FlagManagementService(
        IFlagRepository flags,
        IAuditRepository audit,
        IUnitOfWork unitOfWork,
        IFlagCache cache,
        IFlagChangeBroadcaster broadcaster,
        IClock clock,
        IMetricsCollector metrics)
    {
        _flags = flags;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _cache = cache;
        _broadcaster = broadcaster;
        _clock = clock;
        _metrics = metrics;
    }

    public async Task<FlagDto> CreateAsync(CreateFlagRequest request, string actor, CancellationToken cancellationToken = default)
    {
        FlagValidator.ValidateKey(request.Key);
        FlagValidator.ValidateName(request.Name);

        if (await _flags.ExistsAsync(request.Key, cancellationToken).ConfigureAwait(false))
        {
            throw new ConflictException($"Flag '{request.Key}' already exists.");
        }

        var now = _clock.UtcNow;
        var flag = FeatureFlag.Create(request.Key.Trim(), request.Name.Trim(), request.Description?.Trim(), now);
        await _flags.AddAsync(flag, cancellationToken).ConfigureAwait(false);

        var after = FlagMapper.ToDto(flag);
        await _audit.AppendAsync(
            ImmutableAuditEntry.Create(
                now,
                actor,
                AuditAction.FlagCreated,
                $"Created flag '{flag.Key}'.",
                flag.Key,
                afterJson: JsonSerializer.Serialize(after, JsonOptions)),
            cancellationToken).ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InvalidateAll(flag.Key, "created", flag.Version, now);
        await RefreshFlagCountAsync(cancellationToken).ConfigureAwait(false);
        return after;
    }

    public async Task<IReadOnlyList<FlagDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var flags = await _flags.ListAsync(cancellationToken).ConfigureAwait(false);
        return flags.OrderBy(f => f.Key, StringComparer.Ordinal).Select(FlagMapper.ToDto).ToList();
    }

    public async Task<FlagDto> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var flag = await RequireFlagAsync(key, cancellationToken).ConfigureAwait(false);
        return FlagMapper.ToDto(flag);
    }

    public async Task<FlagDto> UpdateEnvironmentAsync(
        string key,
        string environmentName,
        UpdateEnvironmentRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (!FlagEnvironments.TryParse(environmentName, out var environment))
        {
            throw new ValidationException($"Unknown environment '{environmentName}'.");
        }

        var flag = await RequireFlagAsync(key, cancellationToken).ConfigureAwait(false);
        var config = flag.RequireEnvironment(environment);
        var before = EnvironmentSnapshot.From(flag, environment);

        FlagMapper.Apply(config, request);
        FlagValidator.ValidateEnvironmentConfig(config);

        var now = _clock.UtcNow;
        config.Version += 1;
        config.UpdatedAt = now;
        flag.Version += 1;
        flag.UpdatedAt = now;

        var after = EnvironmentSnapshot.From(flag, environment);
        var diff = SnapshotDiff.Compare(before, after);

        await _audit.AppendAsync(
            ImmutableAuditEntry.Create(
                now,
                actor,
                AuditAction.EnvironmentUpdated,
                $"Updated {environment.ToApiString()} configuration for '{flag.Key}'.",
                flag.Key,
                environment.ToApiString(),
                JsonSerializer.Serialize(before, JsonOptions),
                JsonSerializer.Serialize(after, JsonOptions),
                JsonSerializer.Serialize(diff.Changes, JsonOptions)),
            cancellationToken).ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InvalidateEnvironment(environment, flag.Key, "environment_updated", flag.Version, now);
        return FlagMapper.ToDto(flag);
    }

    public async Task<FlagDto> SetKillSwitchAsync(
        string key,
        KillSwitchRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var flag = await RequireFlagAsync(key, cancellationToken).ConfigureAwait(false);
        var before = flag.KillSwitch.Clone();
        var now = _clock.UtcNow;

        flag.KillSwitch.Enabled = request.Enabled;
        flag.KillSwitch.Reason = request.Enabled ? request.Reason : null;
        flag.KillSwitch.ActivatedAt = request.Enabled ? now : null;
        flag.KillSwitch.ActivatedBy = request.Enabled ? actor : null;
        flag.Version += 1;
        flag.UpdatedAt = now;

        var action = request.Enabled ? AuditAction.KillSwitchActivated : AuditAction.KillSwitchCleared;
        await _audit.AppendAsync(
            ImmutableAuditEntry.Create(
                now,
                actor,
                action,
                request.Enabled
                    ? $"Activated kill switch for '{flag.Key}'."
                    : $"Cleared kill switch for '{flag.Key}'.",
                flag.Key,
                beforeJson: JsonSerializer.Serialize(before, JsonOptions),
                afterJson: JsonSerializer.Serialize(flag.KillSwitch, JsonOptions)),
            cancellationToken).ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InvalidateAll(flag.Key, request.Enabled ? "kill_switch_on" : "kill_switch_off", flag.Version, now);
        return FlagMapper.ToDto(flag);
    }

    public async Task<PromotionResponse> PromoteAsync(
        string key,
        PromoteRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (!FlagEnvironments.TryParse(request.From, out var from) ||
            !FlagEnvironments.TryParse(request.To, out var to))
        {
            throw new ValidationException("Promotion requires valid 'from' and 'to' environments.");
        }

        FlagValidator.ValidatePromotion(from, to);

        var flag = await RequireFlagAsync(key, cancellationToken).ConfigureAwait(false);
        var source = flag.RequireEnvironment(from);
        var target = flag.RequireEnvironment(to);
        var before = EnvironmentSnapshot.From(flag, to);
        var now = _clock.UtcNow;

        target.Enabled = source.Enabled;
        target.RolloutPercentage = source.RolloutPercentage;
        target.DefaultVariant = source.DefaultVariant;
        target.TargetingRules = source.TargetingRules.Select(r => r.Clone()).ToList();
        target.Variants = source.Variants.Select(v => v.Clone()).ToList();
        target.Version += 1;
        target.UpdatedAt = now;
        flag.Version += 1;
        flag.UpdatedAt = now;

        FlagValidator.ValidateEnvironmentConfig(target);

        var after = EnvironmentSnapshot.From(flag, to);
        var diff = SnapshotDiff.Compare(before, after);

        await _audit.AppendAsync(
            ImmutableAuditEntry.Create(
                now,
                actor,
                AuditAction.EnvironmentPromoted,
                $"Promoted '{flag.Key}' from {from.ToApiString()} to {to.ToApiString()}.",
                flag.Key,
                to.ToApiString(),
                JsonSerializer.Serialize(before, JsonOptions),
                JsonSerializer.Serialize(after, JsonOptions),
                JsonSerializer.Serialize(diff.Changes, JsonOptions)),
            cancellationToken).ConfigureAwait(false);

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InvalidateEnvironment(to, flag.Key, "promoted", flag.Version, now);

        return new PromotionResponse
        {
            FlagKey = flag.Key,
            From = from.ToApiString(),
            To = to.ToApiString(),
            Version = flag.Version,
            Before = before,
            After = after,
            Diff = diff.Changes
        };
    }

    private async Task<FeatureFlag> RequireFlagAsync(string key, CancellationToken cancellationToken)
    {
        FlagValidator.ValidateKey(key);
        return await _flags.GetByKeyAsync(key, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"Flag '{key}' was not found.");
    }

    private void InvalidateEnvironment(FlagEnvironment environment, string flagKey, string action, long version, DateTimeOffset now)
    {
        _cache.Invalidate(environment);
        _broadcaster.Publish(new FlagChangeEvent(flagKey, environment.ToApiString(), action, version, now));
    }

    private void InvalidateAll(string flagKey, string action, long version, DateTimeOffset now)
    {
        _cache.Invalidate();
        foreach (var environment in FlagEnvironments.All)
        {
            _broadcaster.Publish(new FlagChangeEvent(flagKey, environment.ToApiString(), action, version, now));
        }
    }

    private async Task RefreshFlagCountAsync(CancellationToken cancellationToken)
    {
        var flags = await _flags.ListAsync(cancellationToken).ConfigureAwait(false);
        _metrics.SetFlagCount(flags.Count);
    }
}
