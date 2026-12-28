using Cozinema.Api.Accounts;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Cozinema.Api.IntegrationTests.Accounts;

/// <summary>The whole API, with a fake Google and an extra private address.</summary>
internal sealed class LoginApi : IAsyncDisposable
{
    public const string PrivatePath = "/test/private";

    private readonly WebApplication _app;

    private LoginApi(WebApplication app, FakeGoogle google)
    {
        _app = app;
        Google = google;
    }

    public FakeGoogle Google { get; }

    public static async Task<LoginApi> StartAsync(
        string connectionString, string? firstAdministrator = null, Action<WebApplication>? map = null)
    {
        var google = new FakeGoogle();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["ConnectionStrings:Database"] = connectionString;
        builder.Configuration["Site:Url"] = ApiFactory.SiteUrl;
        builder.Configuration["Authentication:Google:ClientId"] = FakeGoogle.ClientId;
        builder.Configuration["Authentication:Google:ClientSecret"] = FakeGoogle.ClientSecret;
        builder.Configuration["Administration:FirstAdministratorEmail"] = firstAdministrator;
        builder.AddApi();
        builder.Services.Configure<OpenIdConnectOptions>(
            GoogleLogin.Scheme, options => options.BackchannelHttpHandler = google);

        var app = builder.Build();
        app.UseApi();
        app.MapGet(PrivatePath, () => "private");
        map?.Invoke(app);
        await app.StartAsync(TestContext.Current.CancellationToken);
        return new LoginApi(app, google);
    }

    /// <summary>A browser: it keeps cookies and informs the origin, but the test follows the redirects.</summary>
    public HttpClient CreateBrowser()
    {
        var client = new HttpClient(new CookieContainerHandler { InnerHandler = _app.GetTestServer().CreateHandler() })
        {
            // Behind the proxy the API sees another host, so this one is not in the settings.
            BaseAddress = new Uri("https://api.internal"),
        };
        client.DefaultRequestHeaders.Add("Origin", ApiFactory.SiteUrl);
        return client;
    }

    /// <summary>Goes to Google and back. Returns the last answer of the API.</summary>
    public async Task<HttpResponseMessage> LoginAsync(HttpClient browser, string? returnUrl = null)
    {
        var authorization = await StartLoginAsync(browser, returnUrl);
        return await browser.GetAsync(Google.Accept(authorization).PathAndQuery, TestContext.Current.CancellationToken);
    }

    public static async Task<Uri> StartLoginAsync(HttpClient browser, string? returnUrl = null)
    {
        var query = returnUrl is null ? "" : $"?returnUrl={Uri.EscapeDataString(returnUrl)}";
        using var start = await browser.GetAsync($"/api/v1/auth/login{query}", TestContext.Current.CancellationToken);
        return start.Headers.Location!;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
