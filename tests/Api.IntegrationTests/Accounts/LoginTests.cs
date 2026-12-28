using System.Net;
using Cozinema.Api.Accounts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Accounts;

public sealed class LoginTests(PostgresFixture postgres)
{
    private const string FirstEmail = "ana@example.com";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_creates_the_account_once_and_opens_the_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var browser = api.CreateBrowser();

        using var first = await api.LoginAsync(browser, "/pratos/onigiri?porcoes=2");
        using var page = await browser.GetAsync(LoginApi.PrivatePath, Cancellation);
        api.Google.Claims["name"] = "Ana Maria";
        api.Google.Claims["email"] = "new@example.com";
        using var second = await api.LoginAsync(api.CreateBrowser());

        Assert.Equal((HttpStatusCode.Redirect, "/pratos/onigiri?porcoes=2"), (first.StatusCode, first.Headers.Location?.ToString()));
        Assert.Equal("/", second.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(["google-ana|new@example.com|Ana Maria|Member"], await UsersAsync(database));
    }

    [Fact]
    public async Task Session_cookie_is_protected_and_lasts_14_days()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);

        using var response = await api.LoginAsync(api.CreateBrowser());

        var cookie = Assert.Single(
            response.Headers.GetValues("Set-Cookie"), value => value.StartsWith($"{Session.CookieName}=", StringComparison.Ordinal));
        Assert.Contains("; path=/;", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; httponly", cookie, StringComparison.OrdinalIgnoreCase);
        var expires = DateTimeOffset.Parse(
            cookie.Split("expires=")[1].Split(';')[0], System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(expires - DateTimeOffset.UtcNow, TimeSpan.FromDays(13.9), TimeSpan.FromDays(14));
    }

    [Fact]
    public async Task Google_receives_only_what_the_login_needs()
    {
        await using var api = await LoginApi.StartAsync(await MigratedAsync());

        var authorization = await LoginApi.StartLoginAsync(api.CreateBrowser());

        var query = QueryHelpers.ParseQuery(authorization.Query);
        Assert.Equal($"{ApiFactory.SiteUrl}/api/v1/auth/callback", query["redirect_uri"]);
        Assert.Equal("openid email profile", query["scope"]);
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.False(query.ContainsKey("client_secret"));
    }

    [Theory]
    [InlineData("/", "/")]
    [InlineData("/conta?x=1#y", "/conta?x=1#y")]
    [InlineData("/apiario", "/apiario")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("conta", "/")]
    [InlineData("https://evil.test", "/")]
    [InlineData("//evil.test", "/")]
    [InlineData("/\\evil.test", "/")]
    [InlineData("/\t/evil.test", "/")]
    [InlineData("/a\r\nSet-Cookie: x=1", "/")]
    [InlineData("/api/v1/auth/login", "/")]
    [InlineData("/API?x=1", "/")]
    public void Login_only_returns_to_a_page_of_the_site(string? value, string expected) =>
        Assert.Equal(expected, ReturnPath.From(value));

    [Fact]
    public void A_very_long_return_path_becomes_the_home_page() =>
        Assert.Equal("/", ReturnPath.From("/" + new string('a', 500)));

    [Fact]
    public async Task Return_address_of_another_site_is_ignored()
    {
        await using var api = await LoginApi.StartAsync(await MigratedAsync());

        using var response = await api.LoginAsync(api.CreateBrowser(), "//evil.test");

        Assert.Equal("/", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("nonce", "another")]
    [InlineData("nonce", null)]
    [InlineData("aud", "another-client")]
    [InlineData("email", null)]
    [InlineData("sub", null)]
    public async Task A_token_that_is_not_for_this_login_opens_no_session(string claim, string? value)
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        api.Google.Claims[claim] = value;

        await AssertNoSessionAsync(api, database, api.LoginAsync);
    }

    [Fact]
    public async Task A_token_signed_by_someone_else_opens_no_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        api.Google.SignsWithAnotherKey = true;

        await AssertNoSessionAsync(api, database, api.LoginAsync);
    }

    [Fact]
    public async Task A_login_that_started_in_another_browser_opens_no_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);

        await AssertNoSessionAsync(api, database, async (browser, _) =>
        {
            var fromAttacker = await LoginApi.StartLoginAsync(api.CreateBrowser());
            return await browser.GetAsync(api.Google.Accept(fromAttacker).PathAndQuery, Cancellation);
        });
    }

    [Fact]
    public async Task An_invalid_state_opens_no_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);

        await AssertNoSessionAsync(api, database, async (browser, _) =>
        {
            await LoginApi.StartLoginAsync(browser);
            return await browser.GetAsync("/api/v1/auth/callback?code=the-code&state=forged", Cancellation);
        });
    }

    [Fact]
    public async Task Giving_up_at_google_returns_to_the_site()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);

        await AssertNoSessionAsync(api, database, async (browser, _) =>
        {
            var authorization = await LoginApi.StartLoginAsync(browser);
            return await browser.GetAsync(api.Google.Refuse(authorization).PathAndQuery, Cancellation);
        });
    }

    [Fact]
    public async Task Google_out_of_reach_returns_to_the_site()
    {
        await using var api = await LoginApi.StartAsync(await MigratedAsync());
        api.Google.IsDown = true;

        var location = await LoginApi.StartLoginAsync(api.CreateBrowser());

        Assert.Equal(GoogleLogin.FailedPath, location.ToString());
    }

    [Fact]
    public async Task Database_out_of_reach_at_the_end_returns_to_the_site()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var browser = api.CreateBrowser();
        var authorization = await LoginApi.StartLoginAsync(browser);
        await using var owner = NpgsqlDataSource.Create(database.OwnerConnectionString);
        await owner.ExecuteAsync("DROP TABLE users CASCADE", Cancellation);

        using var response = await browser.GetAsync(api.Google.Accept(authorization).PathAndQuery, Cancellation);

        Assert.Equal(GoogleLogin.FailedPath, response.Headers.Location?.ToString());
        Assert.DoesNotContain(
            response.Headers.GetValues("Set-Cookie"), value => value.StartsWith(Session.CookieName, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(FirstEmail, true, "Administrator")]
    [InlineData(" ANA@example.com ", true, "Administrator")]
    [InlineData(FirstEmail, false, "Member")]
    [InlineData("other@example.com", true, "Member")]
    [InlineData(null, true, "Member")]
    [InlineData("", true, "Member")]
    public async Task First_administrator_needs_the_configured_and_verified_email(string? configured, bool verified, string role)
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString, configured);
        api.Google.Claims["email_verified"] = verified;

        using var response = await api.LoginAsync(api.CreateBrowser());

        Assert.Equal([$"google-ana|{FirstEmail}|Ana|{role}"], await UsersAsync(database));
    }

    [Fact]
    public async Task Configured_email_is_not_promoted_when_there_is_an_administrator()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString, FirstEmail);
        using var first = await api.LoginAsync(api.CreateBrowser());
        api.Google.Claims["sub"] = "google-other";

        using var second = await api.LoginAsync(api.CreateBrowser());

        Assert.Equal(
            [$"google-ana|{FirstEmail}|Ana|Administrator", $"google-other|{FirstEmail}|Ana|Member"],
            await UsersAsync(database));
    }

    [Fact]
    public async Task Without_credentials_only_the_login_is_unavailable()
    {
        await using var api = new ApiFactory(await MigratedAsync());
        var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var login = await client.GetAsync("/api/v1/auth/login", Cancellation);
        using var search = await client.GetAsync("/api/v1/search", Cancellation);

        Assert.Equal((HttpStatusCode.Redirect, HttpStatusCode.OK), (login.StatusCode, search.StatusCode));
        Assert.Equal(GoogleLogin.UnavailablePath, login.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("ClientId")]
    [InlineData("ClientSecret")]
    public void Half_of_the_credentials_is_a_mistake(string only)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Database"] = postgres.ConnectionString;
        builder.Configuration["Site:Url"] = ApiFactory.SiteUrl;
        builder.Configuration[$"Authentication:Google:{only}"] = "value";

        Assert.Throws<InvalidOperationException>(builder.AddApi);
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    [InlineData("Development", true)]
    public void Only_development_replaces_google(string environment, bool allowed)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Configuration["ConnectionStrings:Database"] = postgres.ConnectionString;
        builder.Configuration["Site:Url"] = ApiFactory.SiteUrl;
        builder.Configuration["Authentication:Google:ClientId"] = "id";
        builder.Configuration["Authentication:Google:ClientSecret"] = "secret";
        builder.Configuration["Authentication:Google:Authority"] = "http://google.test";

        var error = Record.Exception(builder.AddApi);

        Assert.Equal(allowed, error is null);
    }

    private static async Task AssertNoSessionAsync(
        LoginApi api, TestDatabase database, Func<HttpClient, string?, Task<HttpResponseMessage>> login)
    {
        var browser = api.CreateBrowser();

        using var response = await login(browser, null);
        using var page = await browser.GetAsync(LoginApi.PrivatePath, Cancellation);

        Assert.Equal(
            (HttpStatusCode.Redirect, GoogleLogin.FailedPath), (response.StatusCode, response.Headers.Location?.ToString()));
        Assert.Equal(HttpStatusCode.Unauthorized, page.StatusCode);
        Assert.Empty(await UsersAsync(database));
    }

    private async Task<string> MigratedAsync() =>
        (await postgres.CreateMigratedDatabaseAsync(Cancellation)).ApiConnectionString;

    private static async Task<string[]> UsersAsync(TestDatabase database)
    {
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        return (string[])(await api.QueryScalarAsync(
            "SELECT coalesce(array_agg(concat_ws('|', google_subject, email, display_name, role) ORDER BY google_subject), '{}') FROM users",
            Cancellation))!;
    }
}
