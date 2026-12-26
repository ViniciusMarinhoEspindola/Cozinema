using Cozinema.Api.Commands;
using Cozinema.Infrastructure.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Seeding;

public sealed class SeedCommandTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Production", false, 1, 0L)]
    [InlineData("Production", true, 0, 7L)]
    [InlineData("Development", false, 0, 7L)]
    public async Task Production_needs_an_explicit_option(string environment, bool allow, int exitCode, long dishes)
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await DatabaseMigrator.RunAsync(
            database.OwnerConnectionString, database.ApiConnectionString, NullLogger.Instance, Cancellation);
        string[] args = allow ? ["seed", "--allow-production"] : ["seed"];
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { Args = args, EnvironmentName = environment });
        builder.Configuration["ConnectionStrings:Database"] = database.ApiConnectionString;

        Assert.Equal(exitCode, await SeedCommand.RunAsync(builder, args));

        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        Assert.Equal(dishes, await api.QueryScalarAsync("SELECT count(*) FROM dishes", Cancellation));
    }
}
