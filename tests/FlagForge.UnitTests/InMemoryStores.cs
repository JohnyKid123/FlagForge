using FlagForge.Application.Abstractions;
using FlagForge.Application.Contracts;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;

namespace FlagForge.UnitTests;

internal sealed class InMemoryFlagRepository : IFlagRepository
{
    private readonly Dictionary<string, FeatureFlag> _flags = new(StringComparer.Ordinal);

    public Task<FeatureFlag?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_flags.TryGetValue(key, out var flag) ? flag : null);

    public Task<IReadOnlyList<FeatureFlag>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<FeatureFlag>>(_flags.Values.ToList());

    public Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        _flags[flag.Key] = flag;
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_flags.ContainsKey(key));
}

internal sealed class InMemoryAuditRepository : IAuditRepository
{
    public List<ImmutableAuditEntry> Entries { get; } = [];

    public Task AppendAsync(ImmutableAuditEntry entry, CancellationToken cancellationToken = default)
    {
        Entries.Add(entry);
        return Task.CompletedTask;
    }

    public Task<AuditPage> QueryAsync(AuditQuery query, CancellationToken cancellationToken = default)
    {
        var items = Entries.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(query.FlagKey))
        {
            items = items.Where(x => x.FlagKey == query.FlagKey);
        }

        var list = items.Select(FlagMapper.ToDto).ToList();
        return Task.FromResult(new AuditPage
        {
            Page = query.Page,
            PageSize = query.PageSize,
            Total = list.Count,
            Items = list
        });
    }
}

internal sealed class NoopUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class RecordingBroadcaster : IFlagChangeBroadcaster
{
    public List<FlagChangeEvent> Events { get; } = [];

    public int SubscriberCount => 0;

    public void Publish(FlagChangeEvent changeEvent) => Events.Add(changeEvent);

    public async IAsyncEnumerable<FlagChangeEvent> SubscribeAsync(
        string environment,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield break;
    }
}

internal sealed class FixedClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
}

internal sealed class NullMetrics : IMetricsCollector
{
    public void RecordEvaluation(bool enabled, string reason)
    {
    }

    public void RecordBatchEvaluation()
    {
    }

    public void RecordCacheHit()
    {
    }

    public void RecordCacheMiss()
    {
    }

    public void SetFlagCount(long count)
    {
    }

    public MetricsSnapshot Snapshot(long sseSubscribers) => new();

    public string ToPrometheus(long sseSubscribers) => string.Empty;
}
