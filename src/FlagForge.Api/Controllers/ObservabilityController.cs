using FlagForge.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace FlagForge.Api.Controllers;

[ApiController]
public sealed class ObservabilityController : ControllerBase
{
    private readonly IMetricsCollector _metrics;
    private readonly IFlagChangeBroadcaster _broadcaster;
    private readonly IFlagRepository _flags;

    public ObservabilityController(
        IMetricsCollector metrics,
        IFlagChangeBroadcaster broadcaster,
        IFlagRepository flags)
    {
        _metrics = metrics;
        _broadcaster = broadcaster;
        _flags = flags;
    }

    [HttpGet("/health")]
    public IActionResult Health() => Ok(new { status = "ok", service = "FlagForge" });

    [HttpGet("/metrics")]
    public async Task<IActionResult> Metrics([FromQuery] string? format, CancellationToken cancellationToken)
    {
        var flags = await _flags.ListAsync(cancellationToken).ConfigureAwait(false);
        _metrics.SetFlagCount(flags.Count);
        var snapshot = _metrics.Snapshot(_broadcaster.SubscriberCount);

        var acceptJson = string.Equals(format, "json", StringComparison.OrdinalIgnoreCase) ||
                         Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        if (acceptJson)
        {
            return Ok(snapshot);
        }

        return Content(_metrics.ToPrometheus(_broadcaster.SubscriberCount), "text/plain; version=0.0.4");
    }
}
