using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Infrastructure.Database;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.Http;

/// <summary>Every error is a ProblemDetails with a stable "code" and no internal detail.</summary>
internal static class Problems
{
    private const string Code = "code";

    public static void AddProblems(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions.TryAdd(Code, CodeFor(context.HttpContext.Response.StatusCode)));

        services.Configure<ExceptionHandlerOptions>(options => options.StatusCodeSelector = exception =>
            DatabaseFailure.IsUnavailable(exception)
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status500InternalServerError);

        // In development the default is to throw, which would hide the 400.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
    }

    public static ProblemHttpResult Answer(string code, int status) =>
        TypedResults.Problem(statusCode: status, extensions: new Dictionary<string, object?> { [Code] = code });

    public static ProblemHttpResult ToProblem(this DomainError error)
    {
        var status = error switch
        {
            InvalidRequest => StatusCodes.Status400BadRequest,
            RefusedByState => StatusCodes.Status409Conflict,
            _ when error == Errors.NotFound => StatusCodes.Status404NotFound,
            _ => throw new InvalidOperationException($"No HTTP status for error '{error.Code}'."),
        };
        var extensions = new Dictionary<string, object?> { [Code] = error.Code };
        if (error is InvalidRequest invalid)
        {
            extensions["errors"] = invalid.Fields;
        }
        else if (error is RefusedByState { Field: { } field })
        {
            extensions["errors"] = new Dictionary<string, string[]> { [field] = [error.Message] };
        }

        return TypedResults.Problem(statusCode: status, extensions: extensions);
    }

    private static string CodeFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "invalid_request",
        StatusCodes.Status401Unauthorized => "unauthenticated",
        StatusCodes.Status403Forbidden => "forbidden",
        StatusCodes.Status404NotFound => "not_found",
        StatusCodes.Status413PayloadTooLarge => "payload_too_large",
        StatusCodes.Status415UnsupportedMediaType => "unsupported_media_type",
        StatusCodes.Status503ServiceUnavailable => "service_unavailable",
        _ => "internal_error",
    };
}
