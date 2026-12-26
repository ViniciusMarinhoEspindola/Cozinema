using Cozinema.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Cozinema.Api.Health;

internal static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Live only says the process responds, so a database outage does not restart the container.
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = WriteResponseAsync,
        }).AllowAnonymous();

        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(DependencyInjection.ReadyTag),
            ResponseWriter = WriteResponseAsync,
        }).AllowAnonymous();
    }

    // Never exposes which dependency failed or why. The details go to the log.
    private static Task WriteResponseAsync(HttpContext context, HealthReport report) =>
        report.Status == HealthStatus.Unhealthy
            ? Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable).ExecuteAsync(context)
            : context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() }, context.RequestAborted);
}
