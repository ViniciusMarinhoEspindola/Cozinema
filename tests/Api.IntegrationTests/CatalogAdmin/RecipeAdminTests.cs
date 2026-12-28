using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Api.IntegrationTests.CatalogAdmin;

public sealed class RecipeAdminTests(AdminApi api) : IClassFixture<AdminApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_recipe_starts_as_a_draft_with_everything_that_was_filled_in()
    {
        var admin = await api.SignInAsync();
        var (dish, _) = await PublishedAsync(admin, "create");
        var flour = await CreateIngredientAsync(admin, "create flour", reviewed: false, "Cereals");
        var salt = await CreateIngredientAsync(admin, "create salt");

        var created = (await admin.PostAsync("/recipes", Recipe(
            " New ",
            [Line(flour, 0.5m, "Cup", " sifted ", "corn flour"), Line(salt)],
            [Step(" Mix. "), Step("Bake.", 600)],
            dish))).ShouldBe(HttpStatusCode.Created);

        Assert.Equal($"/api/v1/admin/recipes/{created.Id}", created.Location);
        Assert.Equal("Draft", created["status"].GetString());
        Assert.Equal(JsonValueKind.Null, created["published"].ValueKind);
        Assert.Equal(
            (dish, "create", true),
            (created["dish"].GetProperty("id").GetGuid(), created["dish"].GetProperty("name").GetString(),
                created["dish"].GetProperty("hasScene").GetBoolean()));
        var draft = created["draft"];
        Assert.InRange(
            draft.GetProperty("editedAt").GetDateTimeOffset(),
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddMinutes(1));
        AssertJson(
            $$"""
            {
              "name": "New",
              "description": "Text",
              "servings": 2,
              "minutes": 30,
              "difficulty": "Medium",
              "containsAlcohol": true,
              "allergens": { "reviewStatus": "Incomplete", "contains": ["Cereals"], "substitutesCovered": false },
              "ingredients": [
                {
                  "ingredientId": "{{flour}}", "name": "create flour", "quantity": 0.5, "unit": "Cup",
                  "note": "sifted", "substitute": "corn flour"
                },
                {
                  "ingredientId": "{{salt}}", "name": "create salt", "quantity": null, "unit": null,
                  "note": null, "substitute": null
                }
              ],
              "steps": [{ "text": "Mix.", "timerSeconds": null }, { "text": "Bake.", "timerSeconds": 600 }]
            }
            """,
            draft.GetProperty("content"));
        Assert.Equal(HttpStatusCode.NotFound, await admin.GetPublicStatusAsync($"/recipes/{created.Id}"));
        Assert.Single((await admin.GetPublicAsync("/dishes/create")).GetProperty("recipes").EnumerateArray());
    }

    [Fact]
    public async Task A_dish_without_a_scene_is_pointed_out()
    {
        var admin = await api.SignInAsync();
        var dish = (await admin.PostAsync("/dishes", new
        {
            slug = "sceneless",
            name = "Sceneless",
            category = "Food",
            illustration = "plate",
            searchTerms = (string?)null,
        })).ShouldBe(HttpStatusCode.Created);

        var recipe = (await admin.PostAsync("/recipes", Recipe("Sample", dish: dish.Id))).ShouldBe(HttpStatusCode.Created);

        Assert.False(recipe["dish"].GetProperty("hasScene").GetBoolean());
    }

    [Fact]
    public async Task A_change_stays_out_of_the_site_and_out_of_the_search()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "editing");
        var saffron = await CreateIngredientAsync(admin, "editing saffron");
        var before = await PublicAsync();

        var opened = await OpenAsync(admin, id);
        Assert.Equal("Published", opened["status"].GetString());
        AssertJson(opened["published"].GetRawText(), opened["draft"].GetProperty("content"));

        var saved = await SaveAsync(admin, opened, Recipe("Changed", [Line(saffron)], [Step("A."), Step("B.")]));
        Assert.Equal("Changed", ContentOf(saved).GetProperty("name").GetString());
        AssertJson(opened["published"].GetRawText(), saved["published"]);
        Assert.Equal(before, await PublicAsync());

        var draftId = await DraftIdAsync(id);
        Assert.Equal(HttpStatusCode.NotFound, await admin.GetPublicStatusAsync($"/recipes/{draftId}"));
        (await admin.GetAsync($"/recipes/{draftId}")).ShouldFail(HttpStatusCode.NotFound, "not_found");
        (await admin.SendAsync(HttpMethod.Post, $"/recipes/{draftId}/draft"))
            .ShouldFail(HttpStatusCode.NotFound, "not_found");

        async Task<string> PublicAsync() => string.Join(
            Environment.NewLine,
            (await admin.GetPublicAsync($"/recipes/{id}")).GetRawText(),
            (await admin.GetPublicAsync("/dishes/editing")).GetRawText(),
            (await admin.GetPublicAsync("/search?q=saffron")).GetRawText());
    }

    [Fact]
    public async Task Opening_again_goes_on_with_the_same_draft()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "reopen");
        var saved = await SaveAsync(admin, await OpenAsync(admin, id), Recipe("Changed"));

        var again = await OpenAsync(admin, id);

        Assert.Equal(saved.Body.GetRawText(), again.Body.GetRawText());
    }

    [Fact]
    public async Task Two_people_who_open_a_recipe_at_the_same_time_share_one_draft()
    {
        var (ana, bia) = (await api.SignInAsync(), await api.SignInAsync());
        for (var round = 0; round < 5; round++)
        {
            var (_, id) = await PublishedAsync(ana, $"open-race-{round}");

            var answers = await Task.WhenAll(OpenAsync(ana, id), OpenAsync(bia, id));

            Assert.Equal(DraftVersionOf(answers[0]), DraftVersionOf(answers[1]));
            await DraftIdAsync(id);
        }
    }

    [Fact]
    public async Task Saving_replaces_the_lines_and_may_leave_the_draft_incomplete()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "lines");
        var (a, b) = (await CreateIngredientAsync(admin, "lines a"), await CreateIngredientAsync(admin, "lines b"));
        var recipe = await OpenAsync(admin, id);

        recipe = await SaveAsync(
            admin, recipe, Recipe("Sample", [Line(a), Line(b, 2), Line(a, 3)], [Step("1"), Step("2"), Step("3")]));
        recipe = await SaveAsync(admin, recipe, Recipe("Sample", [Line(b), Line(a, 5)], [Step("3"), Step("1")]));
        Assert.Equal(
            [(b, null), (a, 5m)],
            ContentOf(recipe).GetProperty("ingredients").EnumerateArray().Select(line => (
                line.GetProperty("ingredientId").GetGuid(),
                line.GetProperty("quantity").Deserialize<decimal?>())));
        Assert.Equal(
            ["3", "1"],
            ContentOf(recipe).GetProperty("steps").EnumerateArray().Select(step => step.GetProperty("text").GetString()));

        recipe = await SaveAsync(admin, recipe, Recipe("Sample"));
        Assert.Empty(ContentOf(recipe).GetProperty("ingredients").EnumerateArray());
        Assert.Empty(ContentOf(recipe).GetProperty("steps").EnumerateArray());
    }

    [Fact]
    public async Task An_invalid_field_is_named_with_its_line_and_nothing_is_saved()
    {
        var admin = await api.SignInAsync();
        var (dish, id) = await PublishedAsync(admin, "invalid-recipe");
        var salt = await CreateIngredientAsync(admin, "invalid recipe salt");
        var opened = await OpenAsync(admin, id);
        var total = (await admin.GetAsync("/recipes?q=invalid-recipe"))["total"].GetInt32();

        foreach (var (change, field) in new (Action<JsonObject>, string)[]
        {
            (recipe => recipe["name"] = " ", "name"),
            (recipe => recipe["description"] = new string('a', 301), "description"),
            (recipe => recipe["servings"] = 0, "servings"),
            (recipe => recipe["minutes"] = 0, "minutes"),
            (recipe => recipe["ingredients"] = Many(101, Line(salt)), "ingredients"),
            (recipe => recipe["steps"] = Many(31, Step("Mix.")), "steps"),
            (recipe => recipe["ingredients"] = new JsonArray(Node(Line(salt)), null), "ingredients[1]"),
            (recipe => recipe["steps"] = new JsonArray(Node(Step("Mix.")), null), "steps[1]"),
            (recipe => recipe["ingredients"] = Many(1, Line(Guid.NewGuid())), "ingredients[0].ingredientId"),
            (recipe => recipe["ingredients"] = Many(1, Line(salt, 0)), "ingredients[0].quantity"),
            (recipe => recipe["ingredients"] = Many(1, Line(salt, unit: "Cup")), "ingredients[0].unit"),
            (recipe => recipe["ingredients"] = Many(1, Line(salt, note: new string('a', 201))), "ingredients[0].note"),
            (recipe => recipe["ingredients"] = Many(1, Line(salt, substitute: "\0")), "ingredients[0].substitute"),
            (recipe => recipe["steps"] = Many(1, Step(" ")), "steps[0].text"),
            (recipe => recipe["steps"] = Many(1, Step("Mix.", 0)), "steps[0].timerSeconds"),
        })
        {
            var recipe = Recipe("Sample", dish: dish);
            change(recipe);
            (await admin.PostAsync("/recipes", recipe)).ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
            recipe.Remove("dishId");
            (await admin.PutAsync($"/recipes/{id}/draft", DraftVersionOf(opened), recipe))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
        }

        (await admin.PostAsync("/recipes", Recipe("Sample", dish: Guid.NewGuid())))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "dishId");
        await AssertUnchangedAsync(admin, opened);
        Assert.Equal(total, (await admin.GetAsync("/recipes?q=invalid-recipe"))["total"].GetInt32());
    }

    [Theory]
    [InlineData("containsAlcohol")]
    [InlineData("ingredients")]
    [InlineData("steps")]
    [InlineData("difficulty")]
    public async Task What_was_not_answered_is_refused_instead_of_assumed(string field)
    {
        var admin = await api.SignInAsync();
        var (dish, _) = await PublishedAsync(admin, $"missing-{field}".ToLowerInvariant());
        var recipe = Recipe("Sample", dish: dish);
        recipe.Remove(field);

        (await admin.PostAsync("/recipes", recipe)).ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
    }

    [Fact]
    public async Task An_outdated_draft_is_neither_saved_nor_discarded()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "outdated");
        var salt = await CreateIngredientAsync(admin, "outdated salt");
        var seen = await SaveAsync(admin, await OpenAsync(admin, id), Recipe("Same", [Line(salt)], [Step("Old.")]));

        // Only a step is different, which is not in the row that has the version.
        var saved = await SaveAsync(admin, seen, Recipe("Same", [Line(salt)], [Step("New.")]));

        (await admin.PutAsync($"/recipes/{id}/draft", DraftVersionOf(seen), Recipe("Second")))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await admin.DeleteAsync($"/recipes/{id}/draft", DraftVersionOf(seen)))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        await AssertUnchangedAsync(admin, saved);
    }

    [Fact]
    public async Task Discarding_deletes_only_the_changes()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "discard");
        var before = await admin.GetAsync($"/recipes/{id}");
        var changed = await SaveAsync(admin, await OpenAsync(admin, id), Recipe("Changed"));

        (await admin.DeleteAsync($"/recipes/{id}/draft", DraftVersionOf(changed))).ShouldBe(HttpStatusCode.NoContent);

        await AssertUnchangedAsync(admin, before);
        (await admin.PutAsync($"/recipes/{id}/draft", DraftVersionOf(changed), Recipe("Late")))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
    }

    [Fact]
    public async Task Discarding_a_recipe_that_was_never_published_deletes_it()
    {
        var admin = await api.SignInAsync();
        var (dish, _) = await PublishedAsync(admin, "discard-new");
        var salt = await CreateIngredientAsync(admin, "discard new salt");
        var created = (await admin.PostAsync("/recipes", Recipe("New", [Line(salt)], [Step("Mix.")], dish)))
            .ShouldBe(HttpStatusCode.Created);

        (await admin.DeleteAsync($"/recipes/{created.Id}/draft", DraftVersionOf(created)))
            .ShouldBe(HttpStatusCode.NoContent);

        (await admin.GetAsync($"/recipes/{created.Id}")).ShouldFail(HttpStatusCode.NotFound, "not_found");
        await using var context = api.CreateContext();
        Assert.False(await context.Set<RecipeStep>().AnyAsync(step => step.RecipeId == created.Id, Cancellation));
    }

    [Fact]
    public async Task Publishing_puts_the_draft_on_the_site_with_the_same_id()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "publish");
        var saffron = await CreateIngredientAsync(admin, "publish saffron");
        var changed = await SaveAsync(
            admin, await OpenAsync(admin, id), Recipe("Better", [Line(saffron, 1)], [Step("Cut."), Step("Boil.")]));

        var published = (await admin.PostAsync($"/recipes/{id}/publish", DraftVersionOf(changed)))
            .ShouldBe(HttpStatusCode.OK);

        Assert.Equal((id, "Published"), (published.Id, published["status"].GetString()));
        Assert.Equal(JsonValueKind.Null, published["draft"].ValueKind);
        AssertJson(ContentOf(changed).GetRawText(), published["published"]);
        var live = await admin.GetPublicAsync($"/recipes/{id}");
        Assert.Equal("Better", live.GetProperty("name").GetString());
        Assert.Equal("publish saffron", Assert.Single(live.GetProperty("ingredients").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal(["Cut.", "Boil."], live.GetProperty("steps").EnumerateArray().Select(step => step.GetProperty("text").GetString()));
        Assert.Equal(1, (await admin.GetPublicAsync("/search?q=saffron")).GetProperty("total").GetInt32());
        await using var context = api.CreateContext();
        Assert.False(await context.Recipes.AnyAsync(recipe => recipe.RevisionOfId == id, Cancellation));
    }

    [Fact]
    public async Task Publishing_a_new_recipe_puts_its_dish_on_the_site()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "first");
        var dish = await api.AddDishAsync("first", title, published: false);
        var salt = await CreateIngredientAsync(admin, "first salt");
        var created = (await admin.PostAsync("/recipes", Recipe("First", [Line(salt)], [Step("Mix.")], dish.Id)))
            .ShouldBe(HttpStatusCode.Created);
        Assert.Equal(HttpStatusCode.NotFound, await admin.GetPublicStatusAsync("/dishes/first"));

        (await admin.PostAsync($"/recipes/{created.Id}/publish", DraftVersionOf(created))).ShouldBe(HttpStatusCode.OK);

        Assert.Equal(HttpStatusCode.OK, await admin.GetPublicStatusAsync("/dishes/first"));
        Assert.Equal(HttpStatusCode.OK, await admin.GetPublicStatusAsync($"/recipes/{created.Id}"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_is_incomplete_or_not_what_was_seen_is_not_published(bool isNew)
    {
        var admin = await api.SignInAsync();
        var slug = isNew ? "refuse-new" : "refuse-live";
        var (dish, id) = await PublishedAsync(admin, slug);
        var salt = await CreateIngredientAsync(admin, $"{slug} salt");
        var draft = isNew
            ? (await admin.PostAsync("/recipes", Recipe("New", dish: dish))).ShouldBe(HttpStatusCode.Created)
            : await OpenAsync(admin, id);
        var live = (await admin.GetPublicAsync($"/dishes/{slug}")).GetRawText();
        var path = $"/recipes/{draft.Id}/publish";

        var seen = await SaveAsync(admin, draft, Recipe("Changed", steps: [Step("Mix.")]));
        (await admin.PostAsync(path, DraftVersionOf(seen))).ShouldFail(HttpStatusCode.Conflict, "invalid_state", "ingredients");
        seen = await SaveAsync(admin, seen, Recipe("Changed", [Line(salt)]));
        (await admin.PostAsync(path, DraftVersionOf(seen))).ShouldFail(HttpStatusCode.Conflict, "invalid_state", "steps");
        seen = await SaveAsync(admin, seen, Recipe("Changed", [Line(salt)], [Step("Old.")]));
        var last = await SaveAsync(admin, seen, Recipe("Changed", [Line(salt)], [Step("New.")]));
        (await admin.PostAsync(path, DraftVersionOf(seen))).ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await admin.SendAsync(HttpMethod.Post, path)).ShouldFail(HttpStatusCode.BadRequest, "invalid_request");

        await AssertUnchangedAsync(admin, last);
        Assert.Equal(live, (await admin.GetPublicAsync($"/dishes/{slug}")).GetRawText());
    }

    [Fact]
    public async Task Publishing_twice_is_refused()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "twice");
        var opened = await OpenAsync(admin, id);

        var answers = await Task.WhenAll(
            admin.PostAsync($"/recipes/{id}/publish", DraftVersionOf(opened)),
            admin.PostAsync($"/recipes/{id}/publish", DraftVersionOf(opened)));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(answer => answer.Status).Order());
    }

    [Fact]
    public async Task Archiving_takes_the_recipe_out_of_the_site_for_good()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "archive");
        var live = await admin.GetAsync($"/recipes/{id}");

        var archived = (await admin.PostAsync($"/recipes/{id}/archive", live.Version)).ShouldBe(HttpStatusCode.OK);

        Assert.Equal("Archived", archived["status"].GetString());
        AssertJson(live["published"].GetRawText(), archived["published"]);
        Assert.Equal(HttpStatusCode.NotFound, await admin.GetPublicStatusAsync($"/recipes/{id}"));
        Assert.Equal(HttpStatusCode.NotFound, await admin.GetPublicStatusAsync("/dishes/archive"));
        (await admin.SendAsync(HttpMethod.Post, $"/recipes/{id}/draft")).ShouldFail(HttpStatusCode.Conflict, "invalid_state");
        (await admin.PostAsync($"/recipes/{id}/archive", archived.Version))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state");
        (await admin.PostAsync($"/recipes/{id}/publish", archived.Version))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
    }

    [Fact]
    public async Task A_recipe_that_changed_has_a_draft_or_was_never_published_is_not_archived()
    {
        var admin = await api.SignInAsync();
        var (dish, id) = await PublishedAsync(admin, "keep");
        var seen = await admin.GetAsync($"/recipes/{id}");
        var draft = (await admin.PostAsync("/recipes", Recipe("New", dish: dish))).ShouldBe(HttpStatusCode.Created);
        (await admin.PostAsync($"/recipes/{draft.Id}/archive", draft.Version))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state");

        var opened = await OpenAsync(admin, id);
        (await admin.PostAsync($"/recipes/{id}/archive", opened.Version))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state");
        (await admin.PostAsync($"/recipes/{id}/publish", DraftVersionOf(opened))).ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsync($"/recipes/{id}/archive", seen.Version)).ShouldFail(HttpStatusCode.Conflict, "edit_conflict");

        Assert.Equal(HttpStatusCode.OK, await admin.GetPublicStatusAsync($"/recipes/{id}"));
    }

    [Fact]
    public async Task Archiving_while_someone_starts_to_edit_never_leaves_both()
    {
        var (ana, bia) = (await api.SignInAsync(), await api.SignInAsync());
        for (var round = 0; round < 5; round++)
        {
            var (_, id) = await PublishedAsync(ana, $"archive-race-{round}");
            var seen = await ana.GetAsync($"/recipes/{id}");

            var answers = await Task.WhenAll(
                ana.PostAsync($"/recipes/{id}/archive", seen.Version),
                bia.SendAsync(HttpMethod.Post, $"/recipes/{id}/draft"));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Select(answer => answer.Status).Order());
        }
    }

    [Fact]
    public async Task An_ingredient_that_is_only_in_a_draft_is_not_deleted()
    {
        var admin = await api.SignInAsync();
        var (_, id) = await PublishedAsync(admin, "in-draft");
        var salt = await CreateIngredientAsync(admin, "in draft salt");
        await SaveAsync(admin, await OpenAsync(admin, id), Recipe("Changed", [Line(salt)]));
        var ingredient = await admin.GetAsync($"/ingredients/{salt}");

        (await admin.DeleteAsync($"/ingredients/{salt}", ingredient.Version))
            .ShouldFail(HttpStatusCode.Conflict, "in_use");
    }

    [Fact]
    public async Task The_list_finds_by_recipe_or_dish_and_shows_the_oldest_draft_first()
    {
        var admin = await api.SignInAsync();
        var (dish, live) = await PublishedAsync(admin, "lista-b");
        var (_, editing) = await PublishedAsync(admin, "lista-a");
        var created = (await admin.PostAsync("/recipes", Recipe("Pão da lista", dish: dish)))
            .ShouldBe(HttpStatusCode.Created).Id;
        await OpenAsync(admin, editing);

        Assert.Equal([editing, created, live], await ListAsync("q=LISTÁ-"));
        Assert.Equal([created], await ListAsync("q=pao da"));
        Assert.Equal([created, editing], await ListAsync("q=lista-&hasDraft=true"));
        Assert.Equal([live], await ListAsync("q=lista-&hasDraft=false"));
        var items = (await admin.GetAsync("/recipes?q=lista-&pageSize=2")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal((3, 2), (items["total"].GetInt32(), items["items"].GetArrayLength()));
        Assert.Equal(
            ("Sample", "lista-a", "Published"),
            (items["items"][0].GetProperty("name").GetString(), items["items"][0].GetProperty("dishName").GetString(),
                items["items"][0].GetProperty("status").GetString()));
        Assert.Equal(JsonValueKind.String, items["items"][0].GetProperty("draftEditedAt").ValueKind);
        (await admin.GetAsync("/recipes?pageSize=51")).ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "pageSize");

        async Task<IEnumerable<Guid>> ListAsync(string query) =>
            (await admin.GetAsync($"/recipes?{query}")).ShouldBe(HttpStatusCode.OK)["items"].EnumerateArray()
                .Select(recipe => recipe.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task What_does_not_exist_is_not_found()
    {
        var admin = await api.SignInAsync();
        var path = $"/recipes/{Guid.NewGuid()}";

        foreach (var answer in new[]
        {
            await admin.GetAsync(path),
            await admin.SendAsync(HttpMethod.Post, $"{path}/draft"),
            await admin.PutAsync($"{path}/draft", 1, Recipe("Sample")),
            await admin.DeleteAsync($"{path}/draft", 1),
            await admin.PostAsync($"{path}/publish", 1),
            await admin.PostAsync($"{path}/archive", 1),
        })
        {
            answer.ShouldFail(HttpStatusCode.NotFound, "not_found");
        }
    }

    private static JsonObject Recipe(string name, object[]? ingredients = null, object[]? steps = null, Guid? dish = null)
    {
        var recipe = Node(new
        {
            name,
            description = " Text ",
            servings = 2,
            minutes = 30,
            difficulty = "Medium",
            containsAlcohol = true,
            ingredients = ingredients ?? [],
            steps = steps ?? [],
        }).AsObject();
        if (dish is not null)
        {
            recipe["dishId"] = dish;
        }

        return recipe;
    }

    private static object Line(
        Guid ingredientId,
        decimal? quantity = null,
        string? unit = null,
        string? note = null,
        string? substitute = null) =>
        new { ingredientId, quantity, unit, note, substitute };

    private static object Step(string text, int? timerSeconds = null) => new { text, timerSeconds };

    private static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value, JsonSerializerOptions.Web)!;

    private static JsonArray Many(int count, object line) =>
        [.. Enumerable.Range(0, count).Select(_ => Node(line))];

    /// <summary>A dish on the site with a recipe called "Sample".</summary>
    private async Task<(Guid Dish, Guid Recipe)> PublishedAsync(AdminClient admin, string slug)
    {
        var dish = await api.AddDishAsync(slug, await CreateTitleAsync(admin, slug));
        var recipe = (await admin.GetPublicAsync($"/dishes/{slug}")).GetProperty("recipes")[0];
        return (dish.Id, recipe.GetProperty("id").GetGuid());
    }

    private static async Task<Guid> CreateTitleAsync(AdminClient admin, string dish) =>
        (await admin.PostAsync("/titles", new
        {
            slug = $"{dish}-title",
            name = dish,
            originalName = (string?)null,
            type = "Movie",
            isAnime = false,
            year = (int?)null,
        })).ShouldBe(HttpStatusCode.Created).Id;

    private static async Task<Guid> CreateIngredientAsync(
        AdminClient admin, string name, bool reviewed = true, params string[] allergens) =>
        (await admin.PostAsync("/ingredients", new { name, allergens, allergensReviewed = reviewed }))
            .ShouldBe(HttpStatusCode.Created).Id;

    private static async Task<Answer> OpenAsync(AdminClient admin, Guid id) =>
        (await admin.SendAsync(HttpMethod.Post, $"/recipes/{id}/draft")).ShouldBe(HttpStatusCode.OK);

    private static async Task<Answer> SaveAsync(AdminClient admin, Answer seen, JsonObject recipe) =>
        (await admin.PutAsync($"/recipes/{seen.Id}/draft", DraftVersionOf(seen), recipe)).ShouldBe(HttpStatusCode.OK);

    private static async Task AssertUnchangedAsync(AdminClient admin, Answer recipe) =>
        Assert.Equal(recipe.Body.GetRawText(), (await admin.GetAsync($"/recipes/{recipe.Id}")).Body.GetRawText());

    private static void AssertJson(string expected, JsonElement actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual.GetRawText())), actual.GetRawText());

    private static JsonElement ContentOf(Answer recipe) => recipe["draft"].GetProperty("content");

    private static uint DraftVersionOf(Answer recipe) => recipe["draft"].GetProperty("version").GetUInt32();

    /// <summary>Fails when there is more than one.</summary>
    private async Task<Guid> DraftIdAsync(Guid recipeId)
    {
        await using var context = api.CreateContext();
        return await context.Recipes.Where(recipe => recipe.RevisionOfId == recipeId)
            .Select(recipe => recipe.Id).SingleAsync(Cancellation);
    }
}
