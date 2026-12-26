using Cozinema.Infrastructure.Database;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class DatabaseMigratorTests(PostgresFixture postgres)
{
    private const string InsertDish =
        "INSERT INTO dishes (id, slug, name, category, illustration) "
        + "VALUES (gen_random_uuid(), 'sample', 'Sample', 'Food', 'sample')";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Api_user_reads_and_writes_data()
    {
        await using var api = NpgsqlDataSource.Create((await CreateMigratedAsync()).ApiConnectionString);

        await api.ExecuteAsync(InsertDish, Cancellation);
        await api.ExecuteAsync("UPDATE dishes SET name = 'Changed'", Cancellation);
        Assert.Equal("Changed", await api.QueryScalarAsync("SELECT name FROM dishes", Cancellation));
        await api.ExecuteAsync("DELETE FROM dishes", Cancellation);
        Assert.Equal(0L, await api.QueryScalarAsync("SELECT count(*) FROM dishes", Cancellation));
    }

    [Fact]
    public async Task Api_user_cannot_change_the_schema()
    {
        await using var api = NpgsqlDataSource.Create((await CreateMigratedAsync()).ApiConnectionString);
        string[] forbidden =
        [
            "CREATE TABLE extra (id int)",
            "CREATE TEMPORARY TABLE extra (id int)",
            "CREATE SCHEMA extra",
            "ALTER TABLE dishes ADD COLUMN extra int",
            "DROP TABLE recipe_steps",
            "TRUNCATE recipe_steps",
            "CREATE INDEX ON dishes (name)",
            "CREATE ROLE extra",
            "SELECT * FROM \"__EFMigrationsHistory\"",
        ];

        foreach (var sql in forbidden)
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => api.ExecuteAsync(sql, Cancellation));
            Assert.True(error.SqlState == PostgresErrorCodes.InsufficientPrivilege, $"{sql}: {error.Message}");
        }

        Assert.Equal(0L, await api.QueryScalarAsync("SELECT count(*) FROM recipe_steps", Cancellation));
    }

    [Fact]
    public async Task Slow_query_of_the_api_user_is_canceled()
    {
        var database = await CreateMigratedAsync();
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        await using var owner = NpgsqlDataSource.Create(database.OwnerConnectionString);

        Assert.Equal("5s", await api.QueryScalarAsync("SHOW statement_timeout", Cancellation));
        Assert.Equal("0", await owner.QueryScalarAsync("SHOW statement_timeout", Cancellation));

        var error = await Assert.ThrowsAsync<PostgresException>(
            () => api.ExecuteAsync("SELECT pg_sleep(20)", Cancellation));
        Assert.Equal(PostgresErrorCodes.QueryCanceled, error.SqlState);
    }

    [Fact]
    public async Task Running_again_keeps_the_data_and_updates_the_password()
    {
        var database = await CreateMigratedAsync();
        await using (var api = NpgsqlDataSource.Create(database.ApiConnectionString))
        {
            await api.ExecuteAsync(InsertDish, Cancellation);
        }

        var changed = database with
        {
            ApiConnectionString =
                new NpgsqlConnectionStringBuilder(database.ApiConnectionString) { Password = "new" }.ConnectionString,
        };
        await MigrateAsync(changed);

        await using var withNewPassword = NpgsqlDataSource.Create(changed.ApiConnectionString);
        Assert.Equal(1L, await withNewPassword.QueryScalarAsync("SELECT count(*) FROM dishes", Cancellation));

        await using var withOldPassword = NpgsqlDataSource.Create(database.ApiConnectionString);
        var error = await Assert.ThrowsAsync<PostgresException>(
            () => withOldPassword.QueryScalarAsync("SELECT 1", Cancellation));
        Assert.Equal(PostgresErrorCodes.InvalidPassword, error.SqlState);
    }

    [Fact]
    public async Task Owner_cannot_be_the_api_user()
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => MigrateAsync(database with { ApiConnectionString = database.OwnerConnectionString }));
    }

    [Theory]
    [InlineData("ALTER ROLE {api} SUPERUSER")]
    [InlineData("ALTER ROLE {api} CREATEROLE")]
    [InlineData("GRANT {owner} TO {api}")]
    [InlineData("CREATE TABLE extra (id int); ALTER TABLE extra OWNER TO {api}")]
    [InlineData("CREATE SCHEMA extra AUTHORIZATION {api}")]
    [InlineData("DO $$ BEGIN EXECUTE format('ALTER DATABASE %I OWNER TO {api}', current_database()); END $$")]
    public async Task User_that_controls_the_schema_cannot_be_the_api_user(string setup)
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await RunAsSuperuserAsync(database, "CREATE ROLE {api}; " + setup);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => MigrateAsync(database));

        Assert.Contains("cannot serve the API", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Rights_given_before_are_removed()
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await RunAsSuperuserAsync(
            database,
            """
            CREATE ROLE {api};
            GRANT {api} TO {owner} WITH ADMIN OPTION;
            DO $$ BEGIN EXECUTE format('GRANT ALL ON DATABASE %I TO {api}', current_database()); END $$;
            GRANT ALL ON SCHEMA public TO {api};
            """);

        await MigrateAsync(database);

        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        foreach (var sql in new[] { "CREATE SCHEMA extra", "CREATE TABLE extra (id int)", "CREATE TEMPORARY TABLE extra (id int)" })
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => api.ExecuteAsync(sql, Cancellation));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }

    private async Task RunAsSuperuserAsync(TestDatabase database, string sql)
    {
        var connection = new NpgsqlConnectionStringBuilder(postgres.ConnectionString)
        {
            Database = new NpgsqlConnectionStringBuilder(database.OwnerConnectionString).Database,
        };
        await using var server = NpgsqlDataSource.Create(connection);
        await server.ExecuteAsync(
            sql.Replace("{api}", UserOf(database.ApiConnectionString), StringComparison.Ordinal)
                .Replace("{owner}", UserOf(database.OwnerConnectionString), StringComparison.Ordinal),
            Cancellation);

        static string UserOf(string connectionString) =>
            new NpgsqlConnectionStringBuilder(connectionString).Username!;
    }

    private static Task MigrateAsync(TestDatabase database) =>
        DatabaseMigrator.RunAsync(
            database.OwnerConnectionString, database.ApiConnectionString, NullLogger.Instance, Cancellation);

    private async Task<TestDatabase> CreateMigratedAsync()
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await MigrateAsync(database);
        return database;
    }
}
