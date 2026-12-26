using Cozinema.Infrastructure.Seeding;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cozinema.Api.IntegrationTests.Search;

/// <summary>Searches that people make, over the development dishes.</summary>
public sealed class SearchAcceptanceTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Finds_the_right_dishes()
    {
        (string Text, string Slugs, bool Approximate)[] searches =
        [
            ("friends t5 e9", "sanduiche-com-pao-no-molho", false),
            ("friends 5x09", "sanduiche-com-pao-no-molho", false),
            ("friends t5 e8", "", false),
            ("lamen", "lamen-com-presunto", false),
            ("Lámen", "lamen-com-presunto", false),
            ("bacon", "porco-assado-de-batata", false),
            ("receita do filme ponyo", "lamen-com-presunto", false),
            ("the bear", "omelete-com-batata-chips", false),
            ("lamem", "lamen-com-presunto", true),
            ("ratatuille", "ratatouille-em-rodelas", true),
            ("omelte", "omelete-com-batata-chips", true),
        ];
        var cancellationToken = TestContext.Current.CancellationToken;
        var database = await postgres.CreateMigratedDatabaseAsync(cancellationToken);
        await DatabaseSeeder.RunAsync(database.ApiConnectionString, NullLogger.Instance, cancellationToken);
        await using var api = new ApiFactory(database.ApiConnectionString);
        var client = api.CreateClient();

        foreach (var (text, slugs, approximate) in searches)
        {
            var results = await SearchApi.SearchAsync(client, text);

            Assert.Equal(
                (text, slugs, approximate),
                (text, SearchApi.Slugs(results), results.GetProperty("approximate").GetBoolean()));
        }
    }
}
