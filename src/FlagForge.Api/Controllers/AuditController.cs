using FlagForge.Application.Contracts;
using FlagForge.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlagForge.Api.Controllers;

[ApiController]
[Route("api/audit")]
public sealed class AuditController : ControllerBase
{
    private readonly AuditQueryService _audit;

    public AuditController(AuditQueryService audit)
    {
        _audit = audit;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AuditPage), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuditPage>> Query(
        [FromQuery] string? flagKey,
        [FromQuery] string? environment,
        [FromQuery] string? action,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _audit.QueryAsync(
                new AuditQuery
                {
                    FlagKey = flagKey,
                    Environment = environment,
                    Action = action,
                    From = from,
                    To = to,
                    Page = page,
                    PageSize = pageSize
                },
                cancellationToken)
            .ConfigureAwait(false);
        return Ok(result);
    }
}
