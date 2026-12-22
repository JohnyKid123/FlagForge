using FlagForge.Application.Contracts;
using FlagForge.Domain.Entities;

namespace FlagForge.Application.Abstractions;

public interface IAuditRepository
{
    Task AppendAsync(ImmutableAuditEntry entry, CancellationToken cancellationToken = default);

    Task<AuditPage> QueryAsync(AuditQuery query, CancellationToken cancellationToken = default);
}
