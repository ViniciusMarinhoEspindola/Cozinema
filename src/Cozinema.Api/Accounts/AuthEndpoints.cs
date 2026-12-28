using Cozinema.Api.Http;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.Accounts;

internal static class AuthEndpoints
{
    private const string Tag = "Accounts";

    public static void AddAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new FirstAdministrator(configuration["Administration:FirstAdministratorEmail"]));
        services.AddScoped<SignInHandler>();
        services.AddScoped<GetAccountHandler>();
        services.AddScoped<ExportAccountHandler>();
        services.AddScoped<DeleteAccountHandler>();
    }

    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/auth/login", LoginAsync)
            .AllowAnonymous()
            .WithName("Login")
            .WithTags(Tag)
            .Produces(StatusCodes.Status302Found)
            .ProducesProblems();
        endpoints.MapPost("/auth/logout", (Delegate)LogoutAsync)
            .WithName("Logout")
            .WithTags(Tag)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden);
    }

    /// <summary>Ends the session in this browser. The ones in other devices go on.</summary>
    private static async Task<NoContent> LogoutAsync(HttpContext context)
    {
        await context.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task LoginAsync(
        HttpContext context, IAuthenticationSchemeProvider schemes, string? returnUrl = null)
    {
        if (await schemes.GetSchemeAsync(GoogleLogin.Scheme) is null)
        {
            // A person opened this address, so the answer is a page and not a status.
            context.Response.Redirect(GoogleLogin.UnavailablePath);
            return;
        }

        await GoogleLogin.StartAsync(context, ReturnPath.From(returnUrl));
    }
}
