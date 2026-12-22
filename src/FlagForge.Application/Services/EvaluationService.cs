using FlagForge.Application.Abstractions;
using FlagForge.Application.Contracts;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Evaluation;
using FlagForge.Domain.Exceptions;

namespace FlagForge.Application.Services;

public sealed class EvaluationService
{
    private readonly IFlagRepository _flags;
    private readonly IFlagCache _cache;
    private readonly IMetricsCollector _metrics;

    public EvaluationService(IFlagRepository flags, IFlagCache cache, IMetricsCollector metrics)
    {
        _flags = flags;
        _cache = cache;
        _metrics = metrics;
    }

    public async Task<(EvaluationResponse Response, string ETag, bool NotModified)> EvaluateAsync(
        EvaluateRequest request,
        string? ifNoneMatch,
        CancellationToken cancellationToken = default)
    {
        if (!FlagEnvironments.TryParse(request.Environment, out var environment))
        {
            throw new ValidationException($"Unknown environment '{request.Environment}'.");
        }

        if (string.IsNullOrWhiteSpace(request.FlagKey))
        {
            throw new ValidationException("flagKey is required.");
        }

        var state = await LoadStateAsync(environment, cancellationToken).ConfigureAwait(false);
        if (ETagMatches(ifNoneMatch, state.ETag))
        {
            return (new EvaluationResponse { FlagKey = request.FlagKey }, state.ETag, true);
        }

        var flag = state.Flags.FirstOrDefault(f => string.Equals(f.Key, request.FlagKey, StringComparison.Ordinal));
        var result = FlagEvaluator.Evaluate(flag, environment, FlagMapper.ToDomain(request.Context));
        _metrics.RecordEvaluation(result.Enabled, result.Reason);
        return (FlagMapper.ToResponse(request.FlagKey, result), state.ETag, false);
    }

    public async Task<(BatchEvaluationResponse Response, string ETag, bool NotModified)> EvaluateBatchAsync(
        EvaluateBatchRequest request,
        string? ifNoneMatch,
        CancellationToken cancellationToken = default)
    {
        if (!FlagEnvironments.TryParse(request.Environment, out var environment))
        {
            throw new ValidationException($"Unknown environment '{request.Environment}'.");
        }

        var state = await LoadStateAsync(environment, cancellationToken).ConfigureAwait(false);
        if (ETagMatches(ifNoneMatch, state.ETag))
        {
            return (new BatchEvaluationResponse { Environment = environment.ToApiString(), ETag = state.ETag, Version = state.Version }, state.ETag, true);
        }

        var context = FlagMapper.ToDomain(request.Context);
        var selected = request.FlagKeys is { Count: > 0 }
            ? request.FlagKeys
            : state.Flags.Select(f => f.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();

        var results = new List<EvaluationResponse>(selected.Count);
        foreach (var key in selected)
        {
            var flag = state.Flags.FirstOrDefault(f => string.Equals(f.Key, key, StringComparison.Ordinal));
            var result = FlagEvaluator.Evaluate(flag, environment, context);
            _metrics.RecordEvaluation(result.Enabled, result.Reason);
            results.Add(FlagMapper.ToResponse(key, result));
        }

        _metrics.RecordBatchEvaluation();
        var response = new BatchEvaluationResponse
        {
            Environment = environment.ToApiString(),
            ETag = state.ETag,
            Version = state.Version,
            Results = results
        };

        return (response, state.ETag, false);
    }

    public static bool ETagMatches(string? ifNoneMatch, string etag)
    {
        if (string.IsNullOrWhiteSpace(ifNoneMatch))
        {
            return false;
        }

        foreach (var candidate in ifNoneMatch.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var normalized = candidate.StartsWith("W/", StringComparison.Ordinal) ? candidate[2..] : candidate;
            if (string.Equals(normalized, etag, StringComparison.Ordinal) ||
                string.Equals(normalized.Trim('"'), etag.Trim('"'), StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<CachedEnvironmentState> LoadStateAsync(FlagEnvironment environment, CancellationToken cancellationToken)
    {
        var loadedFromStore = false;
        var state = await _cache.GetAsync(
            environment,
            async ct =>
            {
                loadedFromStore = true;
                return await _flags.ListAsync(ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        if (loadedFromStore)
        {
            _metrics.RecordCacheMiss();
        }
        else
        {
            _metrics.RecordCacheHit();
        }

        return state;
    }
}
