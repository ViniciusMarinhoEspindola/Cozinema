namespace Cozinema.Api.Http;

/// <summary>
/// Refuses a write that did not come from the site, because the browser sends the session cookie even when
/// another site makes the request. Every browser informs the origin of a write.
/// </summary>
internal sealed class SameOriginWritesMiddleware(RequestDelegate next, SiteAddress site)
{
    public Task InvokeAsync(HttpContext context) =>
        !Writes.Is(context.Request)
        || string.Equals(context.Request.Headers.Origin, site.Origin, StringComparison.OrdinalIgnoreCase)
            ? next(context)
            : Problems.Answer("cross_site_request", StatusCodes.Status403Forbidden).ExecuteAsync(context);
}
