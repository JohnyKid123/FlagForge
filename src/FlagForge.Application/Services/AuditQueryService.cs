using FlagForge.Application.Abstractions;
using FlagForge.Application.Contracts;

namespace FlagForge.Application.Services;

public sealed class AuditQueryService
{
    private readonly IAuditRepository _audit;

    public AuditQueryService(IAuditRepository audit)
    {
        _audit = audit;
    }

    public Task<AuditPage> QueryAsync(AuditQuery query, CancellationToken cancellationToken = default)
    {
        query.Page = query.Page < 1 ? 1 : query.Page;
        query.PageSize = query.PageSize is < 1 or > 200 ? 50 : query.PageSize;
        return _audit.QueryAsync(query, cancellationToken);
    }
}
