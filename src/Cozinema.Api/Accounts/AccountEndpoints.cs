using System.Security.Claims;
using Cozinema.Api.Http;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.Accounts;

/// <summary>Each person's own account. The id always comes from the session, never from the request.</summary>
internal static partial class AccountEndpoints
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
        endpoints.MapDelete("/me", DeleteAsync)
            .WithName("DeleteAccount")
            .WithTags(Tag)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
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

    /// <summary>Without the account, the sessions in the other devices are not valid anymore.</summary>
    private static async Task<NoContent> DeleteAsync(
        HttpContext context, DeleteAccountHandler handler, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        var userId = Session.UserIdOf(context.User);
        await handler.HandleAsync(userId, cancellationToken);
        await context.SignOutAsync();
        LogDeleted(loggers.CreateLogger(typeof(AccountEndpoints).FullName!), userId);
        return TypedResults.NoContent();
    }

    [LoggerMessage(LogLevel.Information, "Account {UserId} was deleted by its owner")]
    private static partial void LogDeleted(ILogger logger, Guid userId);
}
