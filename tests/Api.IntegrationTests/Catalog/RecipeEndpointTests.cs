using System.Text.Json;
using Cozinema.Domain.Catalog;

namespace Cozinema.Api.IntegrationTests.Catalog;

public sealed class RecipeEndpointTests(CatalogApi api) : IClassFixture<CatalogApi>
{
    [Fact]
    public async Task Returns_the_recipe_with_ingredients_and_steps_in_order()
    {
        var recipe = await GetRecipeAsync("Classic");

        Assert.False(recipe.TryGetProperty("status", out _));
        Assert.Equal("Classic", recipe.GetProperty("name").GetString());
        Assert.Equal("pie", recipe.GetProperty("dish").GetProperty("slug").GetString());
        Assert.True(recipe.GetProperty("containsAlcohol").GetBoolean());

        var ingredients = recipe.GetProperty("ingredients").EnumerateArray().ToList();
        Assert.Equal(["flour", "egg", "water"], ingredients.Select(item => item.GetProperty("name").GetString()));
        Assert.Equal(0.5m, ingredients[0].GetProperty("quantity").GetDecimal());
        Assert.Equal("Cup", ingredients[0].GetProperty("unit").GetString());
        Assert.Equal("sifted", ingredients[0].GetProperty("note").GetString());
        Assert.Equal("corn flour", ingredients[0].GetProperty("substitute").GetString());
        Assert.Equal(JsonValueKind.Null, ingredients[1].GetProperty("quantity").ValueKind);

        var steps = recipe.GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal(["Mix.", "Bake."], steps.Select(step => step.GetProperty("text").GetString()));
        Assert.Equal(JsonValueKind.Null, steps[0].GetProperty("timerSeconds").ValueKind);
        Assert.Equal(600, steps[1].GetProperty("timerSeconds").GetInt32());
    }

    /// <summary>"Classic" and "Partly reviewed" have an ingredient with a substitute. The others do not.</summary>
    [Theory]
    [InlineData("Classic", "Complete", "Cereals,Eggs")]
    [InlineData("Partly reviewed", "Incomplete", "Cereals,Eggs,Soy")]
    [InlineData("Not reviewed", "Incomplete", "")]
    [InlineData("No allergens", "Complete", "")]
    public async Task Tells_the_known_allergens_and_if_the_review_is_complete(
        string name, string reviewStatus, string contains)
    {
        var allergens = (await GetRecipeAsync(name)).GetProperty("allergens");

        Assert.Equal(reviewStatus, allergens.GetProperty("reviewStatus").GetString());
        Assert.Equal(
            contains.Split(',', StringSplitOptions.RemoveEmptyEntries),
            allergens.GetProperty("contains").EnumerateArray().Select(item => item.GetString()!).Order());
        Assert.False(allergens.GetProperty("substitutesCovered").GetBoolean());
    }

    [Fact]
    public async Task Tells_when_there_is_no_alcohol() =>
        Assert.False((await GetRecipeAsync("No allergens")).GetProperty("containsAlcohol").GetBoolean());

    [Theory]
    [InlineData(RecipeStatus.Draft)]
    [InlineData(RecipeStatus.Pending)]
    [InlineData(RecipeStatus.Rejected)]
    [InlineData(RecipeStatus.Archived)]
    public async Task A_recipe_that_is_not_published_is_not_found(RecipeStatus status)
    {
        // The first belongs to a visible dish, so only its own status hides it.
        await api.AssertNotFoundAsync($"/api/v1/recipes/{api.Recipes[$"{CatalogApi.Secret} {status}"]}");
        await api.AssertNotFoundAsync($"/api/v1/recipes/{api.Recipes[$"{CatalogApi.Secret} only {status}"]}");
    }

    [Fact]
    public async Task A_published_recipe_of_a_dish_without_scene_is_not_found() =>
        await api.AssertNotFoundAsync($"/api/v1/recipes/{api.Recipes["Without scene"]}");

    [Theory]
    [InlineData("0199a000-0000-7000-8000-000000000000")]
    [InlineData("1")]
    [InlineData("'%20OR%201=1%20--")]
    public async Task An_unknown_or_malicious_id_is_not_found(string id) =>
        await api.AssertNotFoundAsync($"/api/v1/recipes/{id}");

    private Task<JsonElement> GetRecipeAsync(string name) => api.GetAsync($"/api/v1/recipes/{api.Recipes[name]}");
}
