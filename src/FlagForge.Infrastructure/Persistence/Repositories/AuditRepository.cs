using FlagForge.Application.Abstractions;
using FlagForge.Application.Contracts;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FlagForge.Infrastructure.Persistence.Repositories;

public sealed class AuditRepository : IAuditRepository
{
    private readonly FlagForgeDbContext _db;

    public AuditRepository(FlagForgeDbContext db)
    {
        _db = db;
    }

    public async Task AppendAsync(ImmutableAuditEntry entry, CancellationToken cancellationToken = default) =>
        await _db.AuditEntries.AddAsync(entry, cancellationToken).ConfigureAwait(false);

    public async Task<AuditPage> QueryAsync(AuditQuery query, CancellationToken cancellationToken = default)
    {
        // SQLite cannot ORDER BY DateTimeOffset, so filter/sort in memory after a provider-safe load.
        IEnumerable<ImmutableAuditEntry> source = await _db.AuditEntries
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(query.FlagKey))
        {
            source = source.Where(x => x.FlagKey == query.FlagKey);
        }

        if (!string.IsNullOrWhiteSpace(query.Environment))
        {
            source = source.Where(x => x.Environment == query.Environment);
        }

        if (!string.IsNullOrWhiteSpace(query.Action) &&
            Enum.TryParse<AuditAction>(query.Action, ignoreCase: true, out var action))
        {
            source = source.Where(x => x.Action == action);
        }

        if (query.From is not null)
        {
            source = source.Where(x => x.OccurredAt >= query.From);
        }

        if (query.To is not null)
        {
            source = source.Where(x => x.OccurredAt <= query.To);
        }

        var materialized = source.OrderByDescending(x => x.OccurredAt).ToList();
        var total = materialized.Count;
        var items = materialized
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return new AuditPage
        {
            Page = query.Page,
            PageSize = query.PageSize,
            Total = total,
            Items = items.Select(FlagMapper.ToDto).ToList()
        };
    }
}
