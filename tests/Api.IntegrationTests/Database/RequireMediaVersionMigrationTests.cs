using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class RequireMediaVersionMigrationTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Undoes_only_the_verifications_without_a_media_version()
    {
        var connection = (await postgres.CreateDatabaseAsync(Cancellation)).OwnerConnectionString;
        await using var context =
            new CozinemaDbContext(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(connection).Options);
        await using var owner = NpgsqlDataSource.Create(connection);
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("AddRowVersions", Cancellation);
        await owner.ExecuteAsync(
            """
            INSERT INTO titles (id, slug, name, type, is_anime) VALUES (gen_random_uuid(), 'a', 'A', 'Movie', false);
            INSERT INTO dishes (id, slug, name, category, illustration)
                VALUES (gen_random_uuid(), 'a', 'A', 'Food', 'plate');
            INSERT INTO appearances
                (id, dish_id, title_id, scene, media_version, starts_at_seconds, timing_status, verified_at)
            SELECT gen_random_uuid(), dishes.id, titles.id, scene, version, 60, 'Verified', now()
            FROM titles, dishes, (VALUES ('with', 'Blu-ray'), ('without', NULL)) AS scenes (scene, version);
            """,
            Cancellation);

        await migrator.MigrateAsync("RequireMediaVersionToVerify", Cancellation);

        Assert.Equal(
            "with:Verified without:Unverified",
            await owner.QueryScalarAsync(
                "SELECT string_agg(scene || ':' || timing_status, ' ' ORDER BY scene) FROM appearances", Cancellation));
    }
}
