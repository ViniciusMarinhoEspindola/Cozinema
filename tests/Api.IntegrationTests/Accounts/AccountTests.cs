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
            columns.Append("verifiedtimings").Order(StringComparer.Ordinal),
            export.EnumerateObject().Select(property => property.Name.ToLowerInvariant()).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Deleting_the_account_ends_its_sessions_everywhere_and_keeps_the_others()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString, "ana@example.com");
        var otherDevice = api.CreateBrowser();
        using var otherLogin = await api.LoginAsync(otherDevice);
        var (ana, bia) = await SignInTwoAsync(api);

        using var deleted = await ana.DeleteAsync(Account, Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(ana));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(otherDevice));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(bia));
        await using var data = NpgsqlDataSource.Create(database.ApiConnectionString);
        Assert.Equal(
            "bia@example.com", await data.QueryScalarAsync("SELECT string_agg(email, ',') FROM users", Cancellation));
    }

    [Fact]
    public async Task Verified_times_are_exported_and_remain_without_the_account()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var (ana, bia) = await SignInTwoAsync(api);
        await using var data = NpgsqlDataSource.Create(database.ApiConnectionString);
        await data.ExecuteAsync(
            """
            INSERT INTO titles (id, slug, name, type, is_anime) VALUES (gen_random_uuid(), 'a', 'Aurora', 'Series', false);
            INSERT INTO episodes (id, title_id, season, number) SELECT gen_random_uuid(), id, 5, 9 FROM titles;
            INSERT INTO dishes (id, slug, name, category, illustration)
                VALUES (gen_random_uuid(), 'a', 'Pie', 'Food', 'plate');
            INSERT INTO appearances (id, dish_id, title_id, episode_id, media_version, starts_at_seconds,
                timing_status, verified_at, verified_by)
            SELECT gen_random_uuid(), dishes.id, titles.id, CASE google_subject WHEN 'google-ana' THEN episodes.id END,
                google_subject, 60, 'Verified', '2026-01-02T03:04:05Z', users.id
            FROM titles, episodes, dishes, users;
            """,
            Cancellation);

        Assert.Equal(
            """[{"dish":"Pie","title":"Aurora","season":5,"episode":9,"mediaVersion":"google-ana","startsAtSeconds":60,"verifiedAt":"2026-01-02T03:04:05+00:00"}]""",
            await TimingsAsync(ana));

        using var deleted = await ana.DeleteAsync(Account, Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(
            "google-ana:Verified:false google-bia:Verified:true",
            await data.QueryScalarAsync(
                """
                SELECT string_agg(concat_ws(':', media_version, timing_status, (verified_by IS NOT NULL)::text), ' '
                    ORDER BY media_version) FROM appearances
                """,
                Cancellation));
        Assert.Contains("google-bia", await TimingsAsync(bia), StringComparison.Ordinal);

        async Task<string> TimingsAsync(HttpClient browser) =>
            (await browser.GetFromJsonAsync<JsonElement>($"{Account}/export", Cancellation))
            .GetProperty("verifiedTimings").GetRawText();
    }

    [Fact]
    public async Task Signing_in_after_deleting_creates_a_new_member()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var browser = api.CreateBrowser();
        using var first = await api.LoginAsync(browser);
        var before = await ExportedIdAsync(browser);
        await using var data = NpgsqlDataSource.Create(database.ApiConnectionString);
        await data.ExecuteAsync("UPDATE users SET role = 'Administrator'", Cancellation);
        using var deleted = await browser.DeleteAsync(Account, Cancellation);

        using var second = await api.LoginAsync(browser);

        Assert.NotEqual(before, await ExportedIdAsync(browser));
        Assert.Equal("Member", await data.QueryScalarAsync("SELECT role FROM users", Cancellation));
    }

    [Fact]
    public async Task Another_site_cannot_delete_the_account()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var browser = api.CreateBrowser();
        using var login = await api.LoginAsync(browser);
        browser.DefaultRequestHeaders.Remove("Origin");

        using var response = await browser.DeleteAsync(Account, Cancellation);

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (response.StatusCode, await StatusAsync(browser)));
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpClient browser)
    {
        using var response = await browser.GetAsync(Account, Cancellation);
        return response.StatusCode;
    }

    private static async Task<string?> ExportedIdAsync(HttpClient browser) =>
        (await browser.GetFromJsonAsync<JsonElement>($"{Account}/export", Cancellation)).GetProperty("id").GetString();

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
