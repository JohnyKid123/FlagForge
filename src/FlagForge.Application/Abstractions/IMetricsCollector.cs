namespace FlagForge.Application.Abstractions;

public sealed class MetricsSnapshot
{
    public long EvaluationsTotal { get; init; }

    public long EvaluationsEnabled { get; init; }

    public long EvaluationsDisabled { get; init; }

    public long KillSwitchHits { get; init; }

    public long BatchEvaluations { get; init; }

    public long CacheHits { get; init; }

    public long CacheMisses { get; init; }

    public long SseSubscribers { get; init; }

    public long Flags { get; init; }
}

public interface IMetricsCollector
{
    void RecordEvaluation(bool enabled, string reason);

    void RecordBatchEvaluation();

    void RecordCacheHit();

    void RecordCacheMiss();

    void SetFlagCount(long count);

    MetricsSnapshot Snapshot(long sseSubscribers);

    string ToPrometheus(long sseSubscribers);
}
