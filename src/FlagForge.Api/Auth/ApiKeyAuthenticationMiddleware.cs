using FlagForge.Application.Services;
using FlagForge.Domain.Entities;
using FlagForge.Domain.Enums;

namespace FlagForge.Api.Auth;

public sealed class ApiKeyAuthenticationMiddleware
{
    public const string HeaderName = "X-Api-Key";
    public const string ItemKey = "FlagForge.ApiKey";

    private readonly RequestDelegate _next;

    public ApiKeyAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ApiKeyService apiKeys)
    {
        if (IsAnonymous(context.Request.Path))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var presented = ReadKey(context.Request);
        var credential = await apiKeys.AuthenticateAsync(presented, context.RequestAborted).ConfigureAwait(false);
        if (credential is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(
                new
                {
                    type = "https://httpstatuses.com/401",
                    title = "Unauthorized",
                    status = 401,
                    detail = "A valid API key is required. Send X-Api-Key or apiKey query parameter."
                },
                options: null,
                contentType: "application/problem+json").ConfigureAwait(false);
            return;
        }

        if (RequiresAdmin(context.Request) && credential.Kind != ApiKeyKind.Admin)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(
                new
                {
                    type = "https://httpstatuses.com/403",
                    title = "Forbidden",
                    status = 403,
                    detail = "This endpoint requires an admin API key."
                },
                options: null,
                contentType: "application/problem+json").ConfigureAwait(false);
            return;
        }

        context.Items[ItemKey] = credential;
        await _next(context).ConfigureAwait(false);
    }

    public static string Actor(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Actor", out var actor) && !string.IsNullOrWhiteSpace(actor))
        {
            return actor.ToString();
        }

        if (context.Items[ItemKey] is ApiKeyCredential credential)
        {
            return credential.Name;
        }

        return "anonymous";
    }

    private static string? ReadKey(HttpRequest request)
    {
        if (request.Headers.TryGetValue(HeaderName, out var header) && !string.IsNullOrWhiteSpace(header))
        {
            return header.ToString();
        }

        if (request.Query.TryGetValue("apiKey", out var query) && !string.IsNullOrWhiteSpace(query))
        {
            return query.ToString();
        }

        return null;
    }

    private static bool IsAnonymous(PathString path) =>
        path.StartsWithSegments("/health") ||
        path.StartsWithSegments("/metrics") ||
        path.StartsWithSegments("/openapi") ||
        path.StartsWithSegments("/swagger") ||
        path == "/";

    private static bool RequiresAdmin(HttpRequest request)
    {
        var path = request.Path;
        if (path.StartsWithSegments("/api/evaluate") || path.StartsWithSegments("/api/stream"))
        {
            return false;
        }

        return path.StartsWithSegments("/api");
    }
}
