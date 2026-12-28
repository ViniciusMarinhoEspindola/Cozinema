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

    [Fact]
    public async Task Export_has_every_column_of_the_person_and_nothing_of_others()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var (ana, _) = await SignInTwoAsync(api);

        using var response = await ana.GetAsync($"{Account}/export", Cancellation);

        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        var text = await response.Content.ReadAsStringAsync(Cancellation);
        Assert.DoesNotContain("bia", text, StringComparison.OrdinalIgnoreCase);
        var export = JsonSerializer.Deserialize<JsonElement>(text);
        Assert.Equal("google-ana", export.GetProperty("googleSubject").GetString());

        // A new column with personal data cannot be forgotten in the export.
        await using var data = NpgsqlDataSource.Create(database.OwnerConnectionString);
        var columns = (string[])(await data.QueryScalarAsync(
            "SELECT array_agg(replace(column_name, '_', '')) FROM information_schema.columns WHERE table_name = 'users'",
            Cancellation))!;
        Assert.Equal(
            columns.Order(StringComparer.Ordinal),
            export.EnumerateObject().Select(property => property.Name.ToLowerInvariant()).Order(StringComparer.Ordinal));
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
