using FlagForge.Application.Abstractions;
using FlagForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlagForge.Infrastructure.Persistence.Repositories;

public sealed class FlagRepository : IFlagRepository
{
    private readonly FlagForgeDbContext _db;

    public FlagRepository(FlagForgeDbContext db)
    {
        _db = db;
    }

    public Task<FeatureFlag?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        _db.Flags.Include(f => f.Environments).FirstOrDefaultAsync(f => f.Key == key, cancellationToken);

    public async Task<IReadOnlyList<FeatureFlag>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.Flags.AsNoTracking().Include(f => f.Environments).ToListAsync(cancellationToken).ConfigureAwait(false);

    public async Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken = default) =>
        await _db.Flags.AddAsync(flag, cancellationToken).ConfigureAwait(false);

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
        _db.Flags.AnyAsync(f => f.Key == key, cancellationToken);
}
