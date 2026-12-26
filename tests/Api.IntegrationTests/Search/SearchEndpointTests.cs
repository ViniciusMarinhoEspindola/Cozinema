using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Cozinema.Api.IntegrationTests.Search;

public sealed class SearchEndpointTests(SearchApi api, PostgresFixture postgres) : IClassFixture<SearchApi>
{
    /// <summary>The dish "torta" is in Aurora (S5 E9, not anime) and in Boreal (S1 E2, anime).</summary>
    [Theory]
    [InlineData("torta aurora t5 e9", "", "aurora")]
    [InlineData("torta boreal t1 e2", "", "boreal")]
    [InlineData("aurora t1 e2", "", null)]
    [InlineData("boreal t5", "", null)]
    [InlineData("aurora e2", "", null)]
    [InlineData("aurora boreal", "", null)]
    [InlineData("t5 e2", "", null)]
    [InlineData("torta", "", "aurora")]
    [InlineData("torta", "&anime=true", "boreal")]
    [InlineData("torta", "&anime=false", "aurora")]
    [InlineData("torta", "&type=Movie", null)]
    [InlineData("aurora", "&anime=true", null)]
    [InlineData("morgenrote", "", "aurora")]
    [InlineData("torta ポニョ", "", "boreal")]
    [InlineData("série aurora temporada 5, episódio 9", "", "aurora")]
    public async Task One_scene_must_match_everything(string text, string filters, string? title)
    {
        var results = await api.SearchAsync(text, filters);

        Assert.Equal(title is null ? "" : "torta", SearchApi.Slugs(results));
        if (title is not null)
        {
            var appearance = results.GetProperty("items")[0].GetProperty("appearance");
            Assert.Equal(title, appearance.GetProperty("title").GetProperty("slug").GetString());
            Assert.Equal(title == "aurora" ? 5 : 1, appearance.GetProperty("season").GetInt32());
            Assert.Equal(title == "aurora" ? 9 : 2, appearance.GetProperty("episode").GetInt32());
        }
    }

    [Theory]
    [InlineData("TORTA DE MACA", "torta")]
    [InlineData("tórta maçã", "torta")]
    [InlineData("ort", "torta")]
    [InlineData("goiabada", "torta")]
    [InlineData("sobremesa cascao", "torta")]
    [InlineData("segredo", "")]
    [InlineData("baunilha", "")]
    [InlineData("misture", "")]
    [InlineData("escondida", "")]
    public async Task Finds_by_dish_extra_words_and_published_ingredients(string text, string slugs) =>
        Assert.Equal(slugs, SearchApi.Slugs(await api.SearchAsync(text)));

    [Fact]
    public async Task Name_of_the_dish_comes_first_then_the_title_then_the_rest() =>
        Assert.Equal("suco-cometa bolo arroz", SearchApi.Slugs(await api.SearchAsync("cometa")));

    [Theory]
    [InlineData("goiabda", "", "torta")]
    [InlineData("tortta aurorra t5 e9", "", "torta")]
    [InlineData("aurorra t1 e2", "", "")]
    [InlineData("aurorra", "&anime=true", "")]
    [InlineData("aurorra boreau", "", "")]
    [InlineData("cometta", "", "suco-cometa bolo arroz")]
    [InlineData("segrdo", "", "")]
    [InlineData("xyzw", "", "")]
    [InlineData("aurorra xyz", "", "")]
    public async Task Forgives_typos_when_nothing_else_is_found(string text, string filters, string slugs)
    {
        var results = await api.SearchAsync(text, filters);

        Assert.Equal(slugs, SearchApi.Slugs(results));
        Assert.Equal(slugs.Length > 0, results.GetProperty("approximate").GetBoolean());
    }

    [Theory]
    [InlineData("bolo", "", "bolo")]
    [InlineData("cometa", "&page=2", "")]
    public async Task An_exact_result_is_never_mixed_with_similar_ones(string text, string filters, string slugs)
    {
        var results = await api.SearchAsync(text, filters);

        Assert.Equal(slugs, SearchApi.Slugs(results));
        Assert.False(results.GetProperty("approximate").GetBoolean());
    }

    [Theory]
    [InlineData("", "arroz bolo suco-cometa torta")]
    [InlineData("&category=Drink", "suco-cometa")]
    [InlineData("&type=Movie", "bolo suco-cometa")]
    [InlineData("&type=Series&anime=true", "arroz torta")]
    public async Task Without_text_lists_the_catalog(string filters, string slugs)
    {
        var results = await api.SearchAsync("", filters);

        Assert.Equal(slugs, SearchApi.Slugs(results));
        Assert.Equal(slugs.Split(' ').Length, results.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Pages_do_not_repeat_or_skip_dishes()
    {
        var first = await api.SearchAsync("", "&page=1&pageSize=3");
        var second = await api.SearchAsync("", "&page=2&pageSize=3");
        var third = await api.SearchAsync("", "&page=3&pageSize=3");

        Assert.Equal(["arroz bolo suco-cometa", "torta", ""], [SearchApi.Slugs(first), SearchApi.Slugs(second), SearchApi.Slugs(third)]);
        Assert.Equal(4, third.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("%", "bolo suco-cometa")]
    [InlineData("100%", "bolo suco-cometa")]
    [InlineData("_", "")]
    [InlineData("\\", "")]
    [InlineData("％", "bolo suco-cometa")]
    [InlineData("b%o", "")]
    [InlineData("' OR 1=1 --", "")]
    [InlineData("'; DROP TABLE dishes; --", "")]
    [InlineData("\0", "arroz bolo suco-cometa torta")]
    [InlineData("🍜", "")]
    [InlineData("\uFFFE", "")]
    public async Task Special_characters_are_plain_text(string text, string slugs) =>
        Assert.Equal(slugs, SearchApi.Slugs(await api.SearchAsync(text)));

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=51", "pageSize")]
    [InlineData("q=1+2+3+4+5+6+7+8+9", "q")]
    [InlineData("type=7", "type")]
    [InlineData("category=7", "category")]
    [InlineData("type=Anime", null)]
    [InlineData("anime=maybe", null)]
    [InlineData("page=abc", null)]
    public async Task Refuses_invalid_requests(string query, string? field) => await AssertRefusedAsync(query, field);

    [Fact]
    public async Task Text_has_a_limit()
    {
        await api.SearchAsync(new string('a', 100));

        // Empty words do not count.
        await api.SearchAsync("receita de 1 2 3 4 5 6 7 8 t5 e9");
        await AssertRefusedAsync($"q={new string('a', 101)}", "q");
    }

    [Fact]
    public async Task A_restored_backup_gives_the_same_results()
    {
        var restored = await postgres.BackUpAndRestoreAsync(api.Database, TestContext.Current.CancellationToken);
        await using var copy = new ApiFactory(restored.ApiConnectionString);
        var client = copy.CreateClient();

        foreach (var text in (string[])["", "torta aurora t5 e9", "maca", "cometa", "goiabda"])
        {
            Assert.Equal(
                (await api.SearchAsync(text)).GetRawText(),
                (await SearchApi.SearchAsync(client, text)).GetRawText());
        }
    }

    private async Task AssertRefusedAsync(string query, string? field)
    {
        using var response = await api.Client.GetAsync(
            $"/api/v1/search?{query}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("invalid_request", problem.GetProperty("code").GetString());

        // A value of the wrong kind is refused before the validation, which knows the field.
        if (field is not null)
        {
            Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
        }
    }
}
