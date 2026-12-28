using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cozinema.Api.Accounts;
using Cozinema.Api.Commands;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Builder;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Accounts;

public sealed class RoleTests(PostgresFixture postgres)
{
    private const string CatalogPath = "/test/catalog";
    private const string Email = "ana@example.com";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Role_changes_what_the_open_session_can_do()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString, map: app =>
            app.MapGet(CatalogPath, () => "catalog").RequireCapability(Capability.ManageCatalog));
        var browser = api.CreateBrowser();

        Assert.Equal((HttpStatusCode.Unauthorized, "unauthenticated"), await OpenCatalogAsync(browser));
        using var login = await api.LoginAsync(browser);
        Assert.Equal((HttpStatusCode.Forbidden, "forbidden"), await OpenCatalogAsync(browser));

        Assert.Equal(0, await SetRoleAsync(database, " ANA@example.com", "Administrator"));
        Assert.Equal((HttpStatusCode.OK, null), await OpenCatalogAsync(browser));

        Assert.Equal(0, await SetRoleAsync(database, Email, "Member"));
        Assert.Equal((HttpStatusCode.Forbidden, "forbidden"), await OpenCatalogAsync(browser));
    }

    [Theory]
    [InlineData("nobody@example.com", "Administrator")]
    [InlineData("%", "Administrator")]
    [InlineData("twice@example.com", "Administrator")]
    [InlineData(Email, "Owner")]
    [InlineData(Email, "1")]
    [InlineData(Email, "administrator")]
    [InlineData(Email, null)]
    public async Task A_role_that_is_not_clear_changes_nothing(string email, string? role)
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var data = NpgsqlDataSource.Create(database.ApiConnectionString);
        await data.ExecuteAsync(
            """
            INSERT INTO users (id, google_subject, email, display_name, role, created_at)
            SELECT gen_random_uuid(), row_number() OVER (), email, 'A', 'Member', now()
            FROM unnest(ARRAY['ana@example.com', 'twice@example.com', 'Twice@example.com']) AS email
            """,
            Cancellation);

        Assert.Equal(1, await SetRoleAsync(database, email, role));

        Assert.Equal(0L, await data.QueryScalarAsync("SELECT count(*) FROM users WHERE role <> 'Member'", Cancellation));
    }

    private static Task<int> SetRoleAsync(TestDatabase database, string email, string? role)
    {
        string[] args = role is null ? ["set-role", email] : ["set-role", email, role];
        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration["ConnectionStrings:Database"] = database.ApiConnectionString;
        return SetRoleCommand.RunAsync(builder, args);
    }

    private static async Task<(HttpStatusCode Status, string? Code)> OpenCatalogAsync(HttpClient browser)
    {
        using var response = await browser.GetAsync(CatalogPath, Cancellation);
        return response.IsSuccessStatusCode
            ? (response.StatusCode, null)
            : (response.StatusCode, (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("code").GetString());
    }
}
