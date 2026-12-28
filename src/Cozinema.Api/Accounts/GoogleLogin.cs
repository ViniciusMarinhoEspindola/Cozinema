using System.Security.Claims;
using Cozinema.Api.Http;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Cozinema.Api.Accounts;

/// <summary>OpenID Connect with Google, by Authorization Code and PKCE. No token of Google is kept.</summary>
internal static partial class GoogleLogin
{
    public const string Scheme = "Google";
    public const string CallbackPath = "/api/v1/auth/callback";

    /// <summary>Where a login that did not work ends. The site explains it.</summary>
    public const string FailedPath = "/entrar?erro=falhou";

    /// <summary>Where the login leads when it is not configured.</summary>
    public const string UnavailablePath = "/entrar?erro=indisponivel";

    private const string Settings = "Authentication:Google";

    // The person is waiting, and the default is one minute.
    private static readonly TimeSpan GoogleTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Without credentials the API works, but nobody signs in.</summary>
    public static AuthenticationBuilder AddGoogleLogin(
        this AuthenticationBuilder authentication, IConfiguration configuration, IHostEnvironment environment)
    {
        var settings = configuration.GetSection(Settings);
        var (clientId, clientSecret) = (settings["ClientId"], settings["ClientSecret"]);
        if (string.IsNullOrWhiteSpace(clientId) && string.IsNullOrWhiteSpace(clientSecret))
        {
            return authentication;
        }

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new InvalidOperationException($"'{Settings}' needs both ClientId and ClientSecret, or none.");
        }

        // Whoever answers for Google can sign in as anyone, so only development may replace it.
        var substitute = settings["Authority"];
        if (substitute is not null && !environment.IsDevelopment())
        {
            throw new InvalidOperationException($"'{Settings}:Authority' only exists in development.");
        }

        var callback = SiteAddress.From(configuration).Origin + CallbackPath;
        return authentication.AddOpenIdConnect(Scheme, options =>
        {
            options.Authority = substitute ?? "https://accounts.google.com";
            options.RequireHttpsMetadata = substitute is null;
            options.ClientId = clientId;
            options.ClientSecret = clientSecret;
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.ResponseMode = OpenIdConnectResponseMode.Query;
            options.UsePkce = true;
            options.CallbackPath = CallbackPath;
            options.RemoteSignOutPath = PathString.Empty;
            options.SaveTokens = false;
            options.MapInboundClaims = false;
            options.DisableTelemetry = true;
            options.BackchannelTimeout = GoogleTimeout;
            options.Scope.Clear();
            options.Scope.Add("openid");
            options.Scope.Add("email");
            options.Scope.Add("profile");

            // Lax is enough, because Google answers with a link and not with a form.
            foreach (var cookie in (CookieBuilder[])[options.CorrelationCookie, options.NonceCookie])
            {
                cookie.SameSite = SameSiteMode.Lax;
                cookie.SecurePolicy = CookieSecurePolicy.Always;
            }

            options.Events.OnRedirectToIdentityProvider = context =>
            {
                context.ProtocolMessage.RedirectUri = callback;
                return Task.CompletedTask;
            };

            // Not OnTokenValidated, which comes before the check of the nonce.
            options.Events.OnTicketReceived = SignInAsync;
            options.Events.OnRemoteFailure = context =>
            {
                LogFailure(LoggerOf(context.HttpContext), context.Failure?.GetType().Name);
                context.Response.Redirect(FailedPath);
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
    }

    /// <summary>Sends the person to Google, or back to the site when Google does not answer.</summary>
    public static async Task StartAsync(HttpContext context, string returnPath)
    {
        try
        {
            await context.ChallengeAsync(
                Scheme, new AuthenticationProperties { RedirectUri = returnPath, IsPersistent = true });
        }
        catch (Exception exception) when (!context.RequestAborted.IsCancellationRequested && !context.Response.HasStarted)
        {
            LogFailure(LoggerOf(context), exception.GetType().Name);
            context.Response.Redirect(FailedPath);
        }
    }

    private static async Task SignInAsync(TicketReceivedContext context)
    {
        var claims = context.Principal!;
        var profile = new GoogleProfile(
            claims.FindFirstValue("sub") ?? "",
            claims.FindFirstValue("email") ?? "",
            string.Equals(claims.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase),
            claims.FindFirstValue("name"));
        var http = context.HttpContext;

        try
        {
            var handler = http.RequestServices.GetRequiredService<SignInHandler>();
            var result = await handler.HandleAsync(profile, http.RequestAborted);
            if (result.IsSuccess)
            {
                context.Principal = Session.For(result.Value);
                LogSignedIn(LoggerOf(http), result.Value.Id);
                return;
            }

            LogFailure(LoggerOf(http), result.Error.Code);
        }
        catch (Exception exception) when (!http.RequestAborted.IsCancellationRequested)
        {
            LogFailure(LoggerOf(http), exception.GetType().Name);
        }

        context.Response.Redirect(FailedPath);
        context.HandleResponse();
    }

    private static ILogger LoggerOf(HttpContext context) =>
        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GoogleLogin).FullName!);

    [LoggerMessage(LogLevel.Information, "Account {UserId} signed in")]
    private static partial void LogSignedIn(ILogger logger, Guid userId);

    // Only the type: the message of the error can have data that Google sent.
    [LoggerMessage(LogLevel.Warning, "A login failed: {Reason}")]
    private static partial void LogFailure(ILogger logger, string? reason);
}
