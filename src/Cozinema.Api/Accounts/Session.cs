using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace Cozinema.Api.Accounts;

/// <summary>
/// The cookie only has the id of the account. The role comes from the database on each request, so losing it,
/// or the whole account, takes effect immediately.
/// </summary>
internal static partial class Session
{
    // Browsers only accept this prefix in a secure cookie that no other host can write.
    public const string CookieName = "__Host-cozinema";

    private const string UserId = "sub";
    private const string RoleName = "role";

    private static readonly TimeSpan Duration = TimeSpan.FromDays(14);

    public static void Configure(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = Duration;
        options.SlidingExpiration = true;

        // An API answers with a status, not with a redirect to a login page.
        options.Events.OnRedirectToLogin = context => Answer(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context =>
        {
            LogDenied(LoggerOf(context.HttpContext), context.HttpContext.User.FindFirstValue(UserId), context.Request.Path);
            return Answer(context, StatusCodes.Status403Forbidden);
        };

        // A public answer is the same for everybody, so it neither reads nor renews the session.
        options.Events.OnCheckSlidingExpiration = context =>
        {
            context.ShouldRenew = context.ShouldRenew && !IsPublic(context.HttpContext);
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = ValidateAsync;
    }

    public static ClaimsPrincipal For(User user) => Principal(new Claim(UserId, user.Id.ToString()));

    /// <summary>Id of who is signed in. Only for routes that need a login.</summary>
    public static Guid UserIdOf(ClaimsPrincipal principal) => Guid.Parse(principal.FindFirstValue(UserId)!);

    public static bool TryGetRole(ClaimsPrincipal principal, [NotNullWhen(true)] out Role? role)
    {
        role = Enum.TryParse<Role>(principal.FindFirstValue(RoleName), out var parsed) ? parsed : null;
        return role is not null;
    }

    private static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (IsPublic(context.HttpContext))
        {
            context.RejectPrincipal();
            return;
        }

        var reader = context.HttpContext.RequestServices.GetRequiredService<IAccountReader>();
        if (Guid.TryParse(context.Principal?.FindFirstValue(UserId), out var id)
            && await reader.FindRoleAsync(id, context.HttpContext.RequestAborted) is { } role)
        {
            context.ReplacePrincipal(
                Principal(new Claim(UserId, id.ToString()), new Claim(RoleName, role.ToString())));
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(context.Scheme.Name);
    }

    // What has no endpoint yet is not public: the login rule decides.
    private static bool IsPublic(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

    private static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

    private static Task Answer(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }

    private static ILogger LoggerOf(HttpContext context) =>
        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(Session).FullName!);

    [LoggerMessage(LogLevel.Warning, "Account {UserId} has no permission for {Path}")]
    private static partial void LogDenied(ILogger logger, string? userId, string? path);
}
