using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Accounts;

public sealed class SessionKeyTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Another_instance_reads_what_the_first_one_protected()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var first = new ApiFactory(database.ApiConnectionString);
        await using var second = new ApiFactory(database.ApiConnectionString);

        var text = ProtectorOf(first).Protect("session");

        Assert.Equal("session", ProtectorOf(second).Unprotect(text));
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        Assert.Equal(1L, await api.QueryScalarAsync("SELECT count(*) FROM data_protection_keys", Cancellation));
    }

    private static IDataProtector ProtectorOf(ApiFactory api) =>
        api.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("test");
}
