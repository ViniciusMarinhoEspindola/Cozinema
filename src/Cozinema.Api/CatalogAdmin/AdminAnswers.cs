using Cozinema.Api.Http;
using Cozinema.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.CatalogAdmin;

/// <summary>What the administration routes have in common.</summary>
internal static class AdminAnswers
{
    private const string Tag = "Catalog administration";

    public static Results<Ok<T>, ProblemHttpResult> ToOk<T>(this Result<T> result)
        where T : notnull =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();

    /// <param name="result">Outcome of the creation.</param>
    /// <param name="location">Address of what was created, when it has one.</param>
    public static Results<Created<T>, ProblemHttpResult> ToCreated<T>(
        this Result<T> result, Func<T, string>? location = null)
        where T : notnull =>
        result.IsSuccess
            ? TypedResults.Created(location?.Invoke(result.Value), result.Value)
            : result.Error.ToProblem();

    public static Results<NoContent, ProblemHttpResult> ToNoContent(this DomainError? error) =>
        error is null ? TypedResults.NoContent() : error.ToProblem();

    /// <summary>Name, tag and errors of a route that only reads.</summary>
    public static void DescribeRead(this RouteHandlerBuilder endpoint, string name, params int[] errors) =>
        endpoint.WithName(name).WithTags(Tag).ProducesProblems(
            [StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, .. errors]);

    /// <summary>Name, tag and errors of a route that changes something.</summary>
    public static void DescribeWrite(this RouteHandlerBuilder endpoint, string name, params int[] errors) =>
        endpoint.DescribeRead(
            name,
            [
                StatusCodes.Status400BadRequest,
                StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge,
                StatusCodes.Status429TooManyRequests,
                .. errors,
            ]);
}
