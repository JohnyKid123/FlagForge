using FlagForge.Domain.Entities;

namespace FlagForge.Application.Abstractions;

public interface IFlagRepository
{
    Task<FeatureFlag?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FeatureFlag>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
}
