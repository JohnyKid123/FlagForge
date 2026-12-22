using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;

namespace FlagForge.Application.Abstractions;

public sealed class CachedEnvironmentState
{
    public required string Environment { get; init; }

    public required string ETag { get; init; }

    public required long Version { get; init; }

    public required IReadOnlyList<FeatureFlag> Flags { get; init; }
}

public interface IFlagCache
{
    Task<CachedEnvironmentState> GetAsync(
        FlagEnvironment environment,
        Func<CancellationToken, Task<IReadOnlyList<FeatureFlag>>> loader,
        CancellationToken cancellationToken = default);

    void Invalidate(FlagEnvironment? environment = null);

    string ComputeETag(FlagEnvironment environment, IReadOnlyList<FeatureFlag> flags);
}
