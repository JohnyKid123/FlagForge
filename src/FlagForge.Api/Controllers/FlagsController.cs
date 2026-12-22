using FlagForge.Api.Auth;
using FlagForge.Application.Contracts;
using FlagForge.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlagForge.Api.Controllers;

[ApiController]
[Route("api/flags")]
public sealed class FlagsController : ControllerBase
{
    private readonly FlagManagementService _flags;

    public FlagsController(FlagManagementService flags)
    {
        _flags = flags;
    }

    [HttpPost]
    [ProducesResponseType(typeof(FlagDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<FlagDto>> Create([FromBody] CreateFlagRequest request, CancellationToken cancellationToken)
    {
        var created = await _flags.CreateAsync(request, ApiKeyAuthenticationMiddleware.Actor(HttpContext), cancellationToken)
            .ConfigureAwait(false);
        return CreatedAtAction(nameof(Get), new { key = created.Key }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<FlagDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FlagDto>>> List(CancellationToken cancellationToken)
    {
        var flags = await _flags.ListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(flags);
    }

    [HttpGet("{key}")]
    [ProducesResponseType(typeof(FlagDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FlagDto>> Get(string key, CancellationToken cancellationToken)
    {
        var flag = await _flags.GetAsync(key, cancellationToken).ConfigureAwait(false);
        return Ok(flag);
    }

    [HttpPut("{key}/environments/{env}")]
    [ProducesResponseType(typeof(FlagDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FlagDto>> UpdateEnvironment(
        string key,
        string env,
        [FromBody] UpdateEnvironmentRequest request,
        CancellationToken cancellationToken)
    {
        var flag = await _flags.UpdateEnvironmentAsync(
                key,
                env,
                request,
                ApiKeyAuthenticationMiddleware.Actor(HttpContext),
                cancellationToken)
            .ConfigureAwait(false);
        return Ok(flag);
    }

    [HttpPost("{key}/kill-switch")]
    [ProducesResponseType(typeof(FlagDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FlagDto>> KillSwitch(
        string key,
        [FromBody] KillSwitchRequest request,
        CancellationToken cancellationToken)
    {
        var flag = await _flags.SetKillSwitchAsync(
                key,
                request,
                ApiKeyAuthenticationMiddleware.Actor(HttpContext),
                cancellationToken)
            .ConfigureAwait(false);
        return Ok(flag);
    }

    [HttpPost("{key}/promote")]
    [ProducesResponseType(typeof(PromotionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PromotionResponse>> Promote(
        string key,
        [FromBody] PromoteRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _flags.PromoteAsync(
                key,
                request,
                ApiKeyAuthenticationMiddleware.Actor(HttpContext),
                cancellationToken)
            .ConfigureAwait(false);
        return Ok(result);
    }
}
