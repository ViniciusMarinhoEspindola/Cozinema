using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class SeparateAllergenReviewMigrationTests(PostgresFixture postgres)
{
    private const string State =
        "SELECT string_agg(name || ':' || coalesce(allergens::text, 'NULL'), ' ' ORDER BY name) FROM ingredients";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Keeps_the_difference_between_not_reviewed_and_no_allergens()
    {
        var connection = (await postgres.CreateDatabaseAsync(Cancellation)).OwnerConnectionString;
        await using var context =
            new CozinemaDbContext(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(connection).Options);
        await using var owner = NpgsqlDataSource.Create(connection);
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("CreateCatalog", Cancellation);
        await owner.ExecuteAsync(
            """
            INSERT INTO ingredients (id, name, allergens) VALUES
                (gen_random_uuid(), 'a', NULL), (gen_random_uuid(), 'b', '{}'), (gen_random_uuid(), 'c', '{Eggs}')
            """,
            Cancellation);

        await migrator.MigrateAsync("SeparateAllergenReview", Cancellation);
        Assert.Equal("a:{} b:{} c:{Eggs}", await owner.QueryScalarAsync(State, Cancellation));
        Assert.Equal(
            "a",
            await owner.QueryScalarAsync(
                "SELECT string_agg(name, ' ') FROM ingredients WHERE NOT allergens_reviewed", Cancellation));

        await migrator.MigrateAsync("CreateCatalog", Cancellation);
        Assert.Equal("a:NULL b:{} c:{Eggs}", await owner.QueryScalarAsync(State, Cancellation));
    }
}
