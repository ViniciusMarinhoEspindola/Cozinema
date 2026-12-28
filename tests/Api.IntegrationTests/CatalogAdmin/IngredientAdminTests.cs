using System.Net;
using Cozinema.Domain.Catalog;

namespace Cozinema.Api.IntegrationTests.CatalogAdmin;

public sealed class IngredientAdminTests(AdminApi api) : IClassFixture<AdminApi>
{
    [Fact]
    public async Task An_ingredient_is_created_read_changed_and_deleted()
    {
        var admin = await api.SignInAsync();

        var created = (await admin.PostAsync("/ingredients", Ingredient(" Molho ", false, "Soy", "Fish", "Soy")))
            .ShouldBe(HttpStatusCode.Created);
        Assert.Equal($"/api/v1/admin/ingredients/{created.Id}", created.Location);
        Assert.Equal("Molho", created["name"].GetString());
        Assert.Equal(["Fish", "Soy"], AllergensOf(created).Order());

        var changed = (await admin.PutAsync($"/ingredients/{created.Id}", created.Version, Ingredient("Farinha", true, "Cereals")))
            .ShouldBe(HttpStatusCode.OK);
        Assert.Equal(["Cereals"], AllergensOf(changed));
        Assert.True(changed["allergensReviewed"].GetBoolean());
        Assert.Equal(changed.Body.GetRawText(), (await admin.GetAsync($"/ingredients/{created.Id}")).Body.GetRawText());

        (await admin.DeleteAsync($"/ingredients/{created.Id}", changed.Version)).ShouldBe(HttpStatusCode.NoContent);
        (await admin.GetAsync($"/ingredients/{created.Id}")).ShouldFail(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task The_list_finds_by_part_of_the_name()
    {
        var admin = await api.SignInAsync();
        await CreateAsync(admin, "Pão de forma");
        await CreateAsync(admin, "Pão de alho");

        var found = (await admin.GetAsync("/ingredients?q=PAO&pageSize=1")).ShouldBe(HttpStatusCode.OK);

        Assert.Equal(2, found["total"].GetInt32());
        Assert.Equal("Pão de alho", Assert.Single(found["items"].EnumerateArray()).GetProperty("name").GetString());
        (await admin.GetAsync("/ingredients?pageSize=51"))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "pageSize");
    }

    [Fact]
    public async Task What_is_invalid_repeated_or_outdated_is_refused_and_nothing_is_saved()
    {
        var admin = await api.SignInAsync();
        await CreateAsync(admin, "Taken");
        var first = await CreateAsync(admin, "First version");
        var path = $"/ingredients/{first.Id}";
        var ingredient = (await admin.PutAsync(path, first.Version, Ingredient("Second version", true)))
            .ShouldBe(HttpStatusCode.OK);

        (await admin.PostAsync("/ingredients", Ingredient(" ", true)))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "name");
        (await admin.PutAsync(path, ingredient.Version, Ingredient(" ", true)))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "name");
        (await admin.PostAsync("/ingredients", Ingredient("New", true, "Unknown")))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
        (await admin.PostAsync("/ingredients", """{"name":"New","allergens":null,"allergensReviewed":true}"""))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
        (await admin.PostAsync("/ingredients", """{"name":"New","allergens":[]}"""))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
        (await admin.PostAsync("/ingredients", Ingredient("Taken", true)))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PutAsync(path, ingredient.Version, Ingredient("Taken", true)))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PutAsync(path, first.Version, Ingredient("Late", true)))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await admin.DeleteAsync(path, first.Version)).ShouldFail(HttpStatusCode.Conflict, "edit_conflict");

        Assert.Equal(ingredient.Body.GetRawText(), (await admin.GetAsync(path)).Body.GetRawText());
    }

    [Theory]
    [InlineData(RecipeStatus.Draft)]
    [InlineData(RecipeStatus.Published)]
    [InlineData(RecipeStatus.Archived)]
    public async Task An_ingredient_of_any_recipe_is_not_deleted(RecipeStatus status)
    {
        var admin = await api.SignInAsync();
        var ingredient = await CreateAsync(admin, $"Used in {status}");
        var title = (await admin.PostAsync("/titles", new
        {
            slug = $"title-{status}".ToLowerInvariant(),
            name = "Aurora",
            originalName = (string?)null,
            type = "Movie",
            isAnime = false,
            year = (int?)null,
        })).ShouldBe(HttpStatusCode.Created);
        var dish = await api.AddDishAsync($"dish-{status}".ToLowerInvariant(), title.Id, published: false);
        await api.AddRecipeAsync(dish.Id, ingredient.Id, status);

        (await admin.DeleteAsync($"/ingredients/{ingredient.Id}", ingredient.Version))
            .ShouldFail(HttpStatusCode.Conflict, "in_use");

        (await admin.GetAsync($"/ingredients/{ingredient.Id}")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task What_does_not_exist_is_not_found()
    {
        var admin = await api.SignInAsync();
        var path = $"/ingredients/{Guid.NewGuid()}";

        (await admin.GetAsync(path)).ShouldFail(HttpStatusCode.NotFound, "not_found");
        (await admin.PutAsync(path, 1, Ingredient("Missing", true))).ShouldFail(HttpStatusCode.NotFound, "not_found");
        (await admin.DeleteAsync(path, 1)).ShouldFail(HttpStatusCode.NotFound, "not_found");
    }

    private static object Ingredient(string name, bool allergensReviewed, params string[] allergens) =>
        new { name, allergens, allergensReviewed };

    private static async Task<Answer> CreateAsync(AdminClient admin, string name) =>
        (await admin.PostAsync("/ingredients", Ingredient(name, false))).ShouldBe(HttpStatusCode.Created);

    private static IEnumerable<string?> AllergensOf(Answer ingredient) =>
        ingredient["allergens"].EnumerateArray().Select(allergen => allergen.GetString());
}
