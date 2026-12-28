using Cozinema.Api.Http;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Authentication;

namespace Cozinema.Api.Accounts;

internal static class AuthEndpoints
{
    private const string Tag = "Accounts";

    public static void AddAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new FirstAdministrator(configuration["Administration:FirstAdministratorEmail"]));
        services.AddScoped<SignInHandler>();
    }

    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/auth/login", LoginAsync)
            .AllowAnonymous()
            .WithName("Login")
            .WithTags(Tag)
            .Produces(StatusCodes.Status302Found)
            .ProducesProblems();
    }

    private static async Task LoginAsync(
        HttpContext context, IAuthenticationSchemeProvider schemes, string? returnUrl = null)
    {
        if (await schemes.GetSchemeAsync(GoogleLogin.Scheme) is null)
        {
            await Problems.Answer("service_unavailable", StatusCodes.Status503ServiceUnavailable).ExecuteAsync(context);
            return;
        }

        await GoogleLogin.StartAsync(context, ReturnPath.From(returnUrl));
    }
}
