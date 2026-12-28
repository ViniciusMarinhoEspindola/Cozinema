using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Accounts;

public sealed class AccountTests(PostgresFixture postgres)
{
    private const string Account = "/api/v1/me";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Each_person_sees_only_their_own_account()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString, "bia@example.com");
        var (ana, bia) = await SignInTwoAsync(api);

        using var response = await ana.GetAsync(Account, Cancellation);

        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal(
            """{"displayName":"Ana","email":"ana@example.com","role":"Member"}""",
            await response.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal(
            """{"displayName":"Bia","email":"bia@example.com","role":"Administrator"}""",
            await bia.GetStringAsync(Account, Cancellation));
    }

    private static async Task<(HttpClient Ana, HttpClient Bia)> SignInTwoAsync(LoginApi api)
    {
        var (ana, bia) = (api.CreateBrowser(), api.CreateBrowser());
        using var first = await api.LoginAsync(ana);
        api.Google.Claims["sub"] = "google-bia";
        api.Google.Claims["email"] = "bia@example.com";
        api.Google.Claims["name"] = "Bia";
        using var second = await api.LoginAsync(bia);
        return (ana, bia);
    }
}
