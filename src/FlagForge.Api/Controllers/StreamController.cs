using System.Text.Json;
using FlagForge.Application.Abstractions;
using FlagForge.Domain.Enums;
using FlagForge.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace FlagForge.Api.Controllers;

[ApiController]
[Route("api/stream")]
public sealed class StreamController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IFlagChangeBroadcaster _broadcaster;

    public StreamController(IFlagChangeBroadcaster broadcaster)
    {
        _broadcaster = broadcaster;
    }

    [HttpGet("{env}")]
    public async Task Stream(string env, CancellationToken cancellationToken)
    {
        if (!FlagEnvironments.TryParse(env, out var environment))
        {
            throw new ValidationException($"Unknown environment '{env}'.");
        }

        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        await Response.WriteAsync($": subscribed {environment.ToApiString()}\n\n", cancellationToken).ConfigureAwait(false);
        await Response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await foreach (var change in _broadcaster.SubscribeAsync(environment.ToApiString(), cancellationToken).ConfigureAwait(false))
            {
                var payload = JsonSerializer.Serialize(change, JsonOptions);
                await Response.WriteAsync($"event: flag-changed\ndata: {payload}\n\n", cancellationToken).ConfigureAwait(false);
                await Response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Client disconnected.
        }
    }
}
