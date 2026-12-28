using Cozinema.Api.Accounts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace Cozinema.Api.Http;

/// <summary>Every endpoint needs a login unless it says otherwise with AllowAnonymous.</summary>
internal static class LoginByDefault
{
    public static void AddLoginByDefault(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(Session.Configure)
            .AddGoogleLogin(configuration, environment);

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }
}
