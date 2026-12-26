namespace Cozinema.Api.Http;

/// <summary>Every error is a ProblemDetails with a stable "code" and no internal detail.</summary>
internal static class Problems
{
    private const string Code = "code";

    public static void AddProblems(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions.TryAdd(Code, CodeFor(context.HttpContext.Response.StatusCode)));
    }

    private static string CodeFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "invalid_request",
        StatusCodes.Status401Unauthorized => "unauthenticated",
        StatusCodes.Status403Forbidden => "forbidden",
        StatusCodes.Status404NotFound => "not_found",
        StatusCodes.Status503ServiceUnavailable => "service_unavailable",
        _ => "internal_error",
    };
}
