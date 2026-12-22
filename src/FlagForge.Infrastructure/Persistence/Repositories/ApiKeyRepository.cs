using FlagForge.Application.Abstractions;
using FlagForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlagForge.Infrastructure.Persistence.Repositories;

public sealed class ApiKeyRepository : IApiKeyRepository
{
    private readonly FlagForgeDbContext _db;

    public ApiKeyRepository(FlagForgeDbContext db)
    {
        _db = db;
    }

    public Task<ApiKeyCredential?> FindByHashAsync(string hash, CancellationToken cancellationToken = default) =>
        _db.ApiKeys.AsNoTracking().FirstOrDefaultAsync(x => x.Hash == hash, cancellationToken);

    public async Task AddAsync(ApiKeyCredential credential, CancellationToken cancellationToken = default) =>
        await _db.ApiKeys.AddAsync(credential, cancellationToken).ConfigureAwait(false);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        _db.ApiKeys.CountAsync(cancellationToken);
}
