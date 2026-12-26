using System.Text.Json;

namespace Cozinema.Api.IntegrationTests.Catalog;

public sealed class DishEndpointTests(CatalogApi api) : IClassFixture<CatalogApi>
{
    [Fact]
    public async Task Returns_the_dish_with_a_summary_of_its_published_recipes()
    {
        var dish = await api.GetAsync("/api/v1/dishes/pie");

        Assert.Equal(
            ["appearances", "category", "illustration", "name", "recipes", "slug"],
            dish.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal("pie", dish.GetProperty("slug").GetString());

        var recipe = Assert.Single(dish.GetProperty("recipes").EnumerateArray());
        Assert.Equal(api.Recipes["Classic"], recipe.GetProperty("id").GetGuid());
        Assert.Equal("Classic", recipe.GetProperty("name").GetString());
        Assert.Equal("Short text.", recipe.GetProperty("description").GetString());
        Assert.Equal(2, recipe.GetProperty("servings").GetInt32());
        Assert.Equal(30, recipe.GetProperty("minutes").GetInt32());
        Assert.Equal("Easy", recipe.GetProperty("difficulty").GetString());
        Assert.Equal(2, recipe.GetProperty("stepCount").GetInt32());
        Assert.True(recipe.GetProperty("containsAlcohol").GetBoolean());
        Assert.False(recipe.TryGetProperty("status", out _));
    }

    [Fact]
    public async Task Returns_each_scene_and_only_a_verified_time()
    {
        var dish = await api.GetAsync("/api/v1/dishes/pie");

        var appearances = dish.GetProperty("appearances").EnumerateArray().ToList();
        Assert.Equal(2, appearances.Count);

        var verified = appearances[0];
        Assert.Equal("aurora", verified.GetProperty("title").GetProperty("slug").GetString());
        Assert.Equal(5, verified.GetProperty("season").GetInt32());
        Assert.Equal(9, verified.GetProperty("episode").GetInt32());
        Assert.Equal("The pie falls.", verified.GetProperty("scene").GetString());
        Assert.Equal("Extended", verified.GetProperty("mediaVersion").GetString());
        Assert.Equal(60, verified.GetProperty("startsAtSeconds").GetInt32());

        var unverified = appearances[1];
        Assert.Equal("boreal", unverified.GetProperty("title").GetProperty("slug").GetString());
        Assert.Equal(2001, unverified.GetProperty("title").GetProperty("year").GetInt32());
        Assert.Equal(JsonValueKind.Null, unverified.GetProperty("season").ValueKind);
        Assert.Equal(JsonValueKind.Null, unverified.GetProperty("episode").ValueKind);
        Assert.False(unverified.TryGetProperty("startsAtSeconds", out _));
    }

    [Fact]
    public async Task Summary_tells_when_there_is_no_alcohol()
    {
        var dish = await api.GetAsync("/api/v1/dishes/soup");

        Assert.Equal(3, dish.GetProperty("recipes").GetArrayLength());
        Assert.All(
            dish.GetProperty("recipes").EnumerateArray(),
            recipe => Assert.False(recipe.GetProperty("containsAlcohol").GetBoolean()));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("only-draft")]
    [InlineData("only-pending")]
    [InlineData("only-rejected")]
    [InlineData("only-archived")]
    [InlineData("without-scene")]
    [InlineData("without-recipe")]
    [InlineData("%25")]
    [InlineData("'%20OR%201=1%20--")]
    public async Task Hidden_unknown_and_malicious_slugs_are_not_found(string slug) =>
        await api.AssertNotFoundAsync($"/api/v1/dishes/{slug}");

    [Fact]
    public async Task A_very_long_slug_is_not_found() =>
        await api.AssertNotFoundAsync($"/api/v1/dishes/{new string('a', 5000)}");
}
