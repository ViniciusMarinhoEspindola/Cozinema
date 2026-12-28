using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class RecipeRevisionsMigrationTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_old_recipe_was_last_edited_when_it_was_created()
    {
        var connection = (await postgres.CreateDatabaseAsync(Cancellation)).OwnerConnectionString;
        await using var context =
            new CozinemaDbContext(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(connection).Options);
        await using var owner = NpgsqlDataSource.Create(connection);
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("AddTimingVerifier", Cancellation);
        var created = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        await owner.ExecuteAsync(
            $"""
            INSERT INTO dishes (id, slug, name, category, illustration)
                VALUES (gen_random_uuid(), 'a', 'A', 'Food', 'plate');
            INSERT INTO recipes (id, dish_id, name, servings, minutes, difficulty, contains_alcohol, status)
            SELECT recipe.id, dishes.id, recipe.name, 1, 1, 'Easy', false, 'Published'
            FROM dishes,
                (VALUES ('{Guid.CreateVersion7(created)}'::uuid, 'dated'), (gen_random_uuid(), 'other'))
                AS recipe (id, name);
            """,
            Cancellation);

        await migrator.MigrateAsync("AddRecipeRevisions", Cancellation);

        Assert.Equal(
            created.UtcDateTime,
            await owner.QueryScalarAsync("SELECT edited_at FROM recipes WHERE name = 'dated'", Cancellation));
        Assert.Equal(
            true,
            await owner.QueryScalarAsync(
                "SELECT edited_at > now() - interval '5 minutes' FROM recipes WHERE name = 'other'", Cancellation));
    }
}
