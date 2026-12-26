using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Cozinema.Api.IntegrationTests.Catalog;

public sealed class TitleEndpointTests(CatalogApi api) : IClassFixture<CatalogApi>
{
    [Fact]
    public async Task Returns_the_title_and_only_its_visible_dishes()
    {
        var title = await api.GetAsync("/api/v1/titles/aurora");

        Assert.Equal("aurora", title.GetProperty("slug").GetString());
        Assert.Equal("Aurora", title.GetProperty("name").GetString());
        Assert.Equal("Ōrora", title.GetProperty("originalName").GetString());
        Assert.Equal("Series", title.GetProperty("type").GetString());
        Assert.True(title.GetProperty("isAnime").GetBoolean());
        Assert.Equal(JsonValueKind.Null, title.GetProperty("year").ValueKind);

        var dishes = title.GetProperty("dishes");
        // In a plain comparison, "Água" would come last.
        Assert.Equal(["agua-de-limao", "pie", "soup"], Slugs(dishes));
        Assert.Equal((1, 20, 3), Paging(dishes));
        Assert.Equal("Food", dishes.GetProperty("items")[0].GetProperty("category").GetString());
        Assert.Equal("plate", dishes.GetProperty("items")[0].GetProperty("illustration").GetString());
    }

    [Fact]
    public async Task Pages_do_not_repeat_or_skip_dishes()
    {
        var first = (await api.GetAsync("/api/v1/titles/aurora?page=1&pageSize=2")).GetProperty("dishes");
        var second = (await api.GetAsync("/api/v1/titles/aurora?page=2&pageSize=2")).GetProperty("dishes");
        var third = (await api.GetAsync("/api/v1/titles/aurora?page=3&pageSize=2")).GetProperty("dishes");

        Assert.Equal(["agua-de-limao", "pie"], Slugs(first));
        Assert.Equal(["soup"], Slugs(second));
        Assert.Equal([], Slugs(third));
        Assert.Equal((3, 2, 3), Paging(third));
    }

    [Theory]
    [InlineData("page=1&pageSize=50")]
    [InlineData("page=10000&pageSize=50")]
    public async Task Accepts_the_limits_of_the_paging(string query) =>
        await api.GetAsync($"/api/v1/titles/aurora?{query}");

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("page=-1", "page")]
    [InlineData("page=10001", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=51", "pageSize")]
    [InlineData("page=abc", null)]
    [InlineData("page=99999999999", null)]
    public async Task Refuses_invalid_paging(string query, string? field)
    {
        using var response = await api.Client.GetAsync(
            $"/api/v1/titles/aurora?{query}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("invalid_request", problem.GetProperty("code").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));

        // A value that is not a number is refused before the validation, which knows the field.
        if (field is not null)
        {
            Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
        }
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("hidden")]
    [InlineData("AURORA")]
    [InlineData("%25")]
    [InlineData("aurora%0A")]
    [InlineData("'%20OR%201=1%20--")]
    [InlineData("a';DROP%20TABLE%20titles;--")]
    public async Task Hidden_unknown_and_malicious_slugs_are_not_found(string slug) =>
        await api.AssertNotFoundAsync($"/api/v1/titles/{slug}");

    private static IEnumerable<string?> Slugs(JsonElement dishes) =>
        dishes.GetProperty("items").EnumerateArray().Select(dish => dish.GetProperty("slug").GetString());

    private static (int Page, int PageSize, int Total) Paging(JsonElement list) =>
        (list.GetProperty("page").GetInt32(), list.GetProperty("pageSize").GetInt32(), list.GetProperty("total").GetInt32());
}
