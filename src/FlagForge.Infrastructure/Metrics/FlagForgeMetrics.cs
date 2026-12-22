using System.Globalization;
using System.Text;
using FlagForge.Application.Abstractions;

namespace FlagForge.Infrastructure.Metrics;

public sealed class FlagForgeMetrics : IMetricsCollector
{
    private long _evaluationsTotal;
    private long _evaluationsEnabled;
    private long _evaluationsDisabled;
    private long _killSwitchHits;
    private long _batchEvaluations;
    private long _cacheHits;
    private long _cacheMisses;
    private long _flags;

    public void RecordEvaluation(bool enabled, string reason)
    {
        Interlocked.Increment(ref _evaluationsTotal);
        if (enabled)
        {
            Interlocked.Increment(ref _evaluationsEnabled);
        }
        else
        {
            Interlocked.Increment(ref _evaluationsDisabled);
        }

        if (string.Equals(reason, "kill_switch", StringComparison.Ordinal))
        {
            Interlocked.Increment(ref _killSwitchHits);
        }
    }

    public void RecordBatchEvaluation() => Interlocked.Increment(ref _batchEvaluations);

    public void RecordCacheHit() => Interlocked.Increment(ref _cacheHits);

    public void RecordCacheMiss() => Interlocked.Increment(ref _cacheMisses);

    public void SetFlagCount(long count) => Interlocked.Exchange(ref _flags, count);

    public MetricsSnapshot Snapshot(long sseSubscribers) => new()
    {
        EvaluationsTotal = Interlocked.Read(ref _evaluationsTotal),
        EvaluationsEnabled = Interlocked.Read(ref _evaluationsEnabled),
        EvaluationsDisabled = Interlocked.Read(ref _evaluationsDisabled),
        KillSwitchHits = Interlocked.Read(ref _killSwitchHits),
        BatchEvaluations = Interlocked.Read(ref _batchEvaluations),
        CacheHits = Interlocked.Read(ref _cacheHits),
        CacheMisses = Interlocked.Read(ref _cacheMisses),
        SseSubscribers = sseSubscribers,
        Flags = Interlocked.Read(ref _flags)
    };

    public string ToPrometheus(long sseSubscribers)
    {
        var snapshot = Snapshot(sseSubscribers);
        var builder = new StringBuilder();
        Append(builder, "flagforge_evaluations_total", "Total flag evaluations.", snapshot.EvaluationsTotal);
        Append(builder, "flagforge_evaluations_enabled_total", "Evaluations that returned enabled.", snapshot.EvaluationsEnabled);
        Append(builder, "flagforge_evaluations_disabled_total", "Evaluations that returned disabled.", snapshot.EvaluationsDisabled);
        Append(builder, "flagforge_kill_switch_hits_total", "Evaluations short-circuited by a kill switch.", snapshot.KillSwitchHits);
        Append(builder, "flagforge_batch_evaluations_total", "Batch evaluation requests.", snapshot.BatchEvaluations);
        Append(builder, "flagforge_cache_hits_total", "Evaluation cache hits.", snapshot.CacheHits);
        Append(builder, "flagforge_cache_misses_total", "Evaluation cache misses.", snapshot.CacheMisses);
        Append(builder, "flagforge_sse_subscribers", "Active SSE subscribers.", snapshot.SseSubscribers);
        Append(builder, "flagforge_flags", "Number of feature flags.", snapshot.Flags);
        return builder.ToString();
    }

    private static void Append(StringBuilder builder, string name, string help, long value)
    {
        builder.Append("# HELP ").Append(name).Append(' ').Append(help).Append('\n');
        builder.Append("# TYPE ").Append(name).Append(" gauge\n");
        builder.Append(name).Append(' ').Append(value.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }
}
