using System.Security.Cryptography;
using System.Text;
using FlagForge.Application.Abstractions;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;

namespace FlagForge.Application.Caching;

public sealed class FlagSnapshotCache : IFlagCache
{
    private readonly object _gate = new();
    private readonly Dictionary<FlagEnvironment, CachedEnvironmentState> _entries = [];

    public async Task<CachedEnvironmentState> GetAsync(
        FlagEnvironment environment,
        Func<CancellationToken, Task<IReadOnlyList<FeatureFlag>>> loader,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(environment, out var cached))
            {
                return cached;
            }
        }

        var flags = await loader(cancellationToken).ConfigureAwait(false);
        var state = Build(environment, flags);

        lock (_gate)
        {
            _entries[environment] = state;
            return state;
        }
    }

    public void Invalidate(FlagEnvironment? environment = null)
    {
        lock (_gate)
        {
            if (environment is null)
            {
                _entries.Clear();
                return;
            }

            _entries.Remove(environment.Value);
        }
    }

    public string ComputeETag(FlagEnvironment environment, IReadOnlyList<FeatureFlag> flags)
    {
        var builder = new StringBuilder();
        builder.Append(environment.ToApiString());
        foreach (var flag in flags.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            var config = flag.GetEnvironment(environment);
            builder.Append('|')
                .Append(flag.Key)
                .Append(':')
                .Append(flag.Version)
                .Append(':')
                .Append(config?.Version ?? 0)
                .Append(':')
                .Append(flag.KillSwitch.Enabled ? '1' : '0');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return $"\"{Convert.ToHexString(hash.AsSpan(0, 16)).ToLowerInvariant()}\"";
    }

    private CachedEnvironmentState Build(FlagEnvironment environment, IReadOnlyList<FeatureFlag> flags)
    {
        var version = flags.Count == 0 ? 0 : flags.Max(f => f.Version);
        return new CachedEnvironmentState
        {
            Environment = environment.ToApiString(),
            Flags = flags,
            Version = version,
            ETag = ComputeETag(environment, flags)
        };
    }
}
