using System.Net;
using Cozinema.Api.Accounts;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Accounts;

public sealed class SessionTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Session_is_valid_in_another_instance()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var first = await LoginApi.StartAsync(database.ApiConnectionString);
        await using var second = await LoginApi.StartAsync(database.ApiConnectionString);

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(second, await CookieAsync(first)));
    }

    [Fact]
    public async Task Logout_ends_the_session_only_in_that_browser()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var (phone, computer) = (api.CreateBrowser(), api.CreateBrowser());
        using var phoneLogin = await api.LoginAsync(phone);
        using var computerLogin = await api.LoginAsync(computer);

        using var logout = await phone.PostAsync("/api/v1/auth/logout", null, Cancellation);
        using var onPhone = await phone.GetAsync(LoginApi.PrivatePath, Cancellation);
        using var onComputer = await computer.GetAsync(LoginApi.PrivatePath, Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.OK), (onPhone.StatusCode, onComputer.StatusCode));
    }

    [Fact]
    public async Task Another_site_cannot_end_the_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var browser = api.CreateBrowser();
        using var login = await api.LoginAsync(browser);
        browser.DefaultRequestHeaders.Remove("Origin");
        browser.DefaultRequestHeaders.Add("Origin", "https://evil.test");

        using var logout = await browser.PostAsync("/api/v1/auth/logout", null, Cancellation);
        using var page = await browser.GetAsync(LoginApi.PrivatePath, Cancellation);

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (logout.StatusCode, page.StatusCode));
    }

    [Fact]
    public async Task Session_of_a_deleted_account_ends_and_its_cookie_is_removed()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var cookie = await CookieAsync(api);
        await using var data = NpgsqlDataSource.Create(database.ApiConnectionString);
        await data.ExecuteAsync("DELETE FROM users", Cancellation);

        using var response = await SendAsync(api, LoginApi.PrivatePath, cookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.StartsWith($"{Session.CookieName}=;", Assert.Single(response.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_changed_cookie_is_not_a_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var cookie = await CookieAsync(api);

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(api, cookie[..^8] + "AAAAAAAA"));
    }

    [Fact]
    public async Task A_public_answer_does_not_depend_on_the_session()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var cookie = await CookieAsync(api);
        await using var owner = NpgsqlDataSource.Create(database.OwnerConnectionString);
        await owner.ExecuteAsync("DROP TABLE users CASCADE", Cancellation);

        using var response = await SendAsync(api, "/api/v1/search", cookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Without_an_answer_from_the_database_the_session_gives_no_access()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var cookie = await CookieAsync(api);
        await using var owner = NpgsqlDataSource.Create(database.OwnerConnectionString);
        await using var connection = await owner.OpenConnectionAsync(Cancellation);
        await using var transaction = await connection.BeginTransactionAsync(Cancellation);
        await using var command = new NpgsqlCommand("LOCK TABLE users IN ACCESS EXCLUSIVE MODE", connection, transaction);
        await command.ExecuteNonQueryAsync(Cancellation);

        using var response = await SendAsync(api, LoginApi.PrivatePath, cookie).WaitAsync(TimeSpan.FromSeconds(15), Cancellation);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("private", await response.Content.ReadAsStringAsync(Cancellation), StringComparison.Ordinal);

        // The account may still exist, so the person stays signed in when the database is back.
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    private static async Task<string> CookieAsync(LoginApi api)
    {
        using var response = await api.LoginAsync(api.CreateBrowser());
        return response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith(Session.CookieName, StringComparison.Ordinal)).Split(';')[0];
    }

    private static async Task<HttpStatusCode> StatusAsync(LoginApi api, string cookie)
    {
        using var response = await SendAsync(api, LoginApi.PrivatePath, cookie);
        return response.StatusCode;
    }

    private static async Task<HttpResponseMessage> SendAsync(LoginApi api, string path, string cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", cookie);
        return await api.CreateBrowser().SendAsync(request, Cancellation);
    }
}
