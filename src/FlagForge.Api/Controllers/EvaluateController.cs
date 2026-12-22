using FlagForge.Application.Contracts;
using FlagForge.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlagForge.Api.Controllers;

[ApiController]
[Route("api/evaluate")]
public sealed class EvaluateController : ControllerBase
{
    private readonly EvaluationService _evaluation;

    public EvaluateController(EvaluationService evaluation)
    {
        _evaluation = evaluation;
    }

    [HttpPost]
    [ProducesResponseType(typeof(EvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public async Task<IActionResult> Evaluate([FromBody] EvaluateRequest request, CancellationToken cancellationToken)
    {
        var ifNoneMatch = Request.Headers.IfNoneMatch.ToString();
        var (response, etag, notModified) = await _evaluation
            .EvaluateAsync(request, ifNoneMatch, cancellationToken)
            .ConfigureAwait(false);

        Response.Headers.ETag = etag;
        if (notModified)
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(response);
    }

    [HttpPost("batch")]
    [ProducesResponseType(typeof(BatchEvaluationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public async Task<IActionResult> EvaluateBatch([FromBody] EvaluateBatchRequest request, CancellationToken cancellationToken)
    {
        var ifNoneMatch = Request.Headers.IfNoneMatch.ToString();
        var (response, etag, notModified) = await _evaluation
            .EvaluateBatchAsync(request, ifNoneMatch, cancellationToken)
            .ConfigureAwait(false);

        Response.Headers.ETag = etag;
        if (notModified)
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(response);
    }
}
