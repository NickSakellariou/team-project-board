using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Modules.Common.API.Tracing;

/// <summary>
/// Opens a span, on the module's own <see cref="ActivitySource"/>, around every request to
/// that module's routes.
/// </summary>
/// <remarks>
/// One class for every module, each passing its source and route prefix. The span sits
/// under ASP.NET Core's request span, so a trace shows which module handled the request.
/// </remarks>
public sealed class ModuleTracingMiddleware(
    RequestDelegate next,
    ActivitySource activitySource,
    PathString basePath)
{
    /// <summary>
    /// Traces the request if it belongs to this module, then passes it on.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <returns>A task that completes when the rest of the pipeline has run.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.Request.Path.StartsWithSegments(basePath, StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        // Why the route template, not the path: ids in the name would make every span unique.
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? basePath.Value;

        using var activity = activitySource.StartActivity($"{activitySource.Name} {context.Request.Method} {route}");

        activity?.SetTag("module", activitySource.Name);
        activity?.SetTag("http.request.method", context.Request.Method);
        activity?.SetTag("http.route", route);

        try
        {
            await next(context);

            activity?.SetTag("http.response.status_code", context.Response.StatusCode);

            // Why only 5xx: a 4xx is the caller's mistake, handled correctly (OpenTelemetry's convention).
            if (context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
            {
                activity?.SetStatus(ActivityStatusCode.Error);
            }
        }
        catch (Exception exception)
        {
            activity?.AddException(exception);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }
}
