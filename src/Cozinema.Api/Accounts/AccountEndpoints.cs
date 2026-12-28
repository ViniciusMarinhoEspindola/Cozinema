using System.Security.Claims;
using Cozinema.Api.Http;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.Accounts;

/// <summary>Each person's own account. The id always comes from the session, never from the request.</summary>
internal static class AccountEndpoints
{
    private const string Tag = "Accounts";

    public static void MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/me", GetAsync)
            .WithName("GetAccount")
            .WithTags(Tag)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
        endpoints.MapGet("/me/export", ExportAsync)
            .WithName("ExportAccount")
            .WithTags(Tag)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<AccountDetails>, ProblemHttpResult>> GetAsync(
        ClaimsPrincipal user, GetAccountHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(Session.UserIdOf(user), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<AccountExport>, ProblemHttpResult>> ExportAsync(
        HttpContext context, ExportAccountHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(Session.UserIdOf(context.User), cancellationToken);
        if (!result.IsSuccess)
        {
            return result.Error.ToProblem();
        }

        context.Response.Headers.ContentDisposition = "attachment; filename=\"cozinema-meus-dados.json\"";
        return TypedResults.Ok(result.Value);
    }
}
