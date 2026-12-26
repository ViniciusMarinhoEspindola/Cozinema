using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class SearchColumnsTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Columns_follow_the_data_and_survive_a_backup()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using (var api = NpgsqlDataSource.Create(database.ApiConnectionString))
        {
            await api.ExecuteAsync(
                """
                INSERT INTO titles (id, slug, name, original_name, type, is_anime)
                VALUES (gen_random_uuid(), 'a', 'Ação', 'Ōrora', 'Movie', false);
                """,
                Cancellation);
            Assert.Equal("acao orora", await api.QueryScalarAsync("SELECT search_text FROM titles", Cancellation));
        }

        var restored = await postgres.BackUpAndRestoreAsync(database, Cancellation);

        await using var copy = NpgsqlDataSource.Create(restored.ApiConnectionString);
        Assert.Equal("acao orora", await copy.QueryScalarAsync("SELECT search_text FROM titles", Cancellation));
        await copy.ExecuteAsync("UPDATE titles SET name = 'Pão', original_name = NULL", Cancellation);
        Assert.Equal("pao ", await copy.QueryScalarAsync("SELECT search_text FROM titles", Cancellation));
    }

    [Fact]
    public async Task What_is_special_in_LIKE_becomes_text()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);

        // unaccent turns the wide percent sign into a plain one, so escaping comes after it.
        var pattern = await api.QueryScalarAsync(@"SELECT search_pattern('É％_\')", Cancellation);

        Assert.Equal(@"%e\%\_\\%", pattern);
    }

    [Fact]
    public async Task Search_by_part_of_a_word_can_use_the_index()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        var connection = new NpgsqlConnectionStringBuilder(database.ApiConnectionString) { Options = "-c enable_seqscan=off" };
        await using var api = NpgsqlDataSource.Create(connection.ConnectionString);

        var plan = await api.QueryScalarAsync(
            "EXPLAIN (FORMAT JSON) SELECT id FROM dishes WHERE search_name LIKE search_pattern('Lámen')", Cancellation);

        Assert.Contains("ix_dishes_search_name", plan?.ToString(), StringComparison.Ordinal);
    }
}
