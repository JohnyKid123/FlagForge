using FlagForge.Domain.Entities;

namespace FlagForge.Application.Abstractions;

public interface IApiKeyRepository
{
    Task<ApiKeyCredential?> FindByHashAsync(string hash, CancellationToken cancellationToken = default);

    Task AddAsync(ApiKeyCredential credential, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
