using System.Net;
using System.Text.Json;
using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Api.IntegrationTests.CatalogAdmin;

public sealed class DishAdminTests(AdminApi api) : IClassFixture<AdminApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_dish_is_created_read_changed_and_deleted_with_its_scenes()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "complete-title");

        var created = (await admin.PostAsync("/dishes", Dish("complete", " Complete "))).ShouldBe(HttpStatusCode.Created);
        Assert.Equal($"/api/v1/admin/dishes/{created.Id}", created.Location);
        Assert.Equal(("Complete", false), (created["name"].GetString(), created["isVisible"].GetBoolean()));

        var changed = (await admin.PutAsync($"/dishes/{created.Id}", created.Version, new
        {
            slug = "complete-drink",
            name = "Drink",
            category = "Drink",
            illustration = "glass",
            searchTerms = "bebida",
        })).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(
            ("complete-drink", "Drink", "Drink", "glass", "bebida"),
            (changed["slug"].GetString(), changed["name"].GetString(), changed["category"].GetString(),
                changed["illustration"].GetString(), changed["searchTerms"].GetString()));

        await AddSceneAsync(admin, created.Id, Scene(title.Id));
        (await admin.DeleteAsync($"/dishes/{created.Id}", changed.Version)).ShouldBe(HttpStatusCode.NoContent);
        (await admin.GetAsync($"/dishes/{created.Id}")).ShouldFail(HttpStatusCode.NotFound, "not_found");
        await using var context = api.CreateContext();
        Assert.False(await context.Set<Appearance>().AnyAsync(scene => scene.DishId == created.Id, Cancellation));
    }

    [Fact]
    public async Task Scenes_are_added_changed_and_deleted()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "scenes-title", episodes: 2);
        var (first, second) = (IdOf(title["episodes"][0]), IdOf(title["episodes"][1]));
        var dish = await CreateDishAsync(admin, "scenes");

        dish = await AddSceneAsync(admin, dish.Id, Scene(title.Id, second, " A scene. ", "Blu-ray", 60));
        dish = await AddSceneAsync(admin, dish.Id, Scene(title.Id, first));
        var scenes = dish["appearances"];
        Assert.Equal([first, second], scenes.EnumerateArray().Select(scene => scene.GetProperty("episodeId").GetGuid()));
        Assert.Equal(
            ("scenes-title", 1, 2, "A scene.", "Blu-ray", 60, "Unverified"),
            (scenes[1].GetProperty("titleName").GetString(), scenes[1].GetProperty("season").GetInt32(),
                scenes[1].GetProperty("episode").GetInt32(), scenes[1].GetProperty("scene").GetString(),
                scenes[1].GetProperty("mediaVersion").GetString(), scenes[1].GetProperty("startsAtSeconds").GetInt32(),
                scenes[1].GetProperty("timingStatus").GetString()));

        var changed = (await admin.PutAsync(PathOf(scenes[1]), VersionOf(scenes[1]), Scene(title.Id, scene: "Another.")))
            .ShouldBe(HttpStatusCode.OK);
        var edited = changed["appearances"].EnumerateArray().Single(scene => IdOf(scene) == IdOf(scenes[1]));
        Assert.Equal("Another.", edited.GetProperty("scene").GetString());
        Assert.Equal(JsonValueKind.Null, edited.GetProperty("episodeId").ValueKind);
        Assert.Equal(JsonValueKind.Null, edited.GetProperty("season").ValueKind);

        (await admin.DeleteAsync(PathOf(edited), VersionOf(edited))).ShouldBe(HttpStatusCode.NoContent);
        Assert.Single((await admin.GetAsync($"/dishes/{dish.Id}"))["appearances"].EnumerateArray());
    }

    [Fact]
    public async Task The_list_shows_what_is_on_the_site_and_finds_by_part_of_the_name()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "list-title");
        await api.AddDishAsync("lista-publica", title.Id);
        await api.AddDishAsync("lista-oculta", title.Id, published: false);

        var list = (await admin.GetAsync("/dishes?q=LISTÁ")).ShouldBe(HttpStatusCode.OK);

        Assert.Equal(2, list["total"].GetInt32());
        Assert.Equal(
            [("lista-oculta", false), ("lista-publica", true)],
            list["items"].EnumerateArray()
                .Select(dish => (dish.GetProperty("name").GetString()!, dish.GetProperty("isVisible").GetBoolean())));
        (await admin.GetAsync("/dishes?page=0")).ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "page");
    }

    [Fact]
    public async Task An_invalid_field_is_named_and_nothing_is_saved()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "invalid-title");
        var other = await CreateTitleAsync(admin, "invalid-other", episodes: 1);
        var dish = await AddSceneAsync(admin, (await CreateDishAsync(admin, "invalid")).Id, Scene(title.Id));
        var scene = dish["appearances"][0];

        foreach (var (body, field) in new[]
        {
            (Dish("Not a slug"), "slug"),
            (Dish("new", name: ""), "name"),
            (Dish("new", illustration: "../plate"), "illustration"),
            (Dish("new", searchTerms: new string('a', 501)), "searchTerms"),
        })
        {
            (await admin.PostAsync("/dishes", body)).ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
            (await admin.PutAsync($"/dishes/{dish.Id}", dish.Version, body))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
        }

        foreach (var (body, field) in new[]
        {
            (Scene(Guid.NewGuid()), "titleId"),
            (Scene(title.Id, Guid.NewGuid()), "episodeId"),
            (Scene(title.Id, IdOf(other["episodes"][0])), "episodeId"),
            (Scene(title.Id, scene: new string('a', 1001)), "scene"),
            (Scene(title.Id, mediaVersion: new string('a', 101)), "mediaVersion"),
            (Scene(title.Id, startsAtSeconds: -1), "startsAtSeconds"),
        })
        {
            (await admin.PostAsync($"/dishes/{dish.Id}/appearances", body))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
            (await admin.PutAsync(PathOf(scene), VersionOf(scene), body))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
        }

        await AssertUnchangedAsync(admin, dish);
    }

    [Fact]
    public async Task What_is_repeated_or_outdated_is_refused_and_nothing_is_saved()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "conflict-title");
        await CreateDishAsync(admin, "taken");
        var seen = await AddSceneAsync(admin, (await CreateDishAsync(admin, "conflict")).Id, Scene(title.Id));
        var scene = seen["appearances"][0];
        (await admin.PutAsync($"/dishes/{seen.Id}", seen.Version, Dish("conflict", "First"))).ShouldBe(HttpStatusCode.OK);
        var saved = (await admin.PutAsync(PathOf(scene), VersionOf(scene), Scene(title.Id, scene: "First")))
            .ShouldBe(HttpStatusCode.OK);

        (await admin.PostAsync("/dishes", Dish("taken"))).ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PostAsync($"/dishes/{seen.Id}/appearances", Scene(title.Id, scene: "First")))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        saved = await AddSceneAsync(admin, seen.Id, Scene(title.Id, scene: "Other"));
        var other = saved["appearances"].EnumerateArray().Single(item => item.GetProperty("scene").GetString() == "Other");
        (await admin.PutAsync(PathOf(other), VersionOf(other), Scene(title.Id, scene: "First")))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PutAsync($"/dishes/{seen.Id}", saved.Version, Dish("taken")))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PutAsync($"/dishes/{seen.Id}", seen.Version, Dish("conflict", "Second")))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await admin.DeleteAsync($"/dishes/{seen.Id}", seen.Version))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await admin.PutAsync(PathOf(scene), VersionOf(scene), Scene(title.Id, scene: "Second")))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await admin.DeleteAsync(PathOf(scene), VersionOf(scene)))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");

        await AssertUnchangedAsync(admin, saved);
    }

    [Fact]
    public async Task The_slug_is_locked_only_while_the_dish_is_on_the_site()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "locked-title");
        var visible = await admin.GetAsync($"/dishes/{(await api.AddDishAsync("locked", title.Id)).Id}");

        (await admin.PutAsync($"/dishes/{visible.Id}", visible.Version, Dish("another")))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state", "slug");
        var renamed = (await admin.PutAsync($"/dishes/{visible.Id}", visible.Version, Dish("locked", "New name")))
            .ShouldBe(HttpStatusCode.OK);
        Assert.True(renamed["isVisible"].GetBoolean());
        Assert.Equal("New name", (await admin.GetPublicAsync("/dishes/locked")).GetProperty("name").GetString());
    }

    [Theory]
    [InlineData(RecipeStatus.Draft)]
    [InlineData(RecipeStatus.Published)]
    [InlineData(RecipeStatus.Archived)]
    public async Task A_dish_with_any_recipe_is_not_deleted(RecipeStatus status)
    {
        var admin = await api.SignInAsync();
        var slug = $"with-{status}".ToLowerInvariant();
        var title = await CreateTitleAsync(admin, $"{slug}-title");
        var salt = (await admin.PostAsync(
            "/ingredients", new { name = $"Salt {status}", allergens = Array.Empty<string>(), allergensReviewed = true }))
            .ShouldBe(HttpStatusCode.Created);
        var added = await api.AddDishAsync(slug, title.Id, published: false);
        await api.AddRecipeAsync(added.Id, salt.Id, status);
        var dish = await admin.GetAsync($"/dishes/{added.Id}");

        (await admin.DeleteAsync($"/dishes/{dish.Id}", dish.Version)).ShouldFail(HttpStatusCode.Conflict, "in_use");

        await AssertUnchangedAsync(admin, dish);
    }

    [Fact]
    public async Task Only_the_last_scene_of_a_visible_dish_is_not_deleted()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "last-title");
        var visible = await admin.GetAsync($"/dishes/{(await api.AddDishAsync("last-visible", title.Id)).Id}");
        var hidden = await admin.GetAsync(
            $"/dishes/{(await api.AddDishAsync("last-hidden", title.Id, published: false)).Id}");
        var only = visible["appearances"][0];

        (await admin.DeleteAsync(PathOf(only), VersionOf(only))).ShouldFail(HttpStatusCode.Conflict, "in_use");
        await AssertUnchangedAsync(admin, visible);

        await AddSceneAsync(admin, visible.Id, Scene(title.Id, scene: "Another."));
        (await admin.DeleteAsync(PathOf(only), VersionOf(only))).ShouldBe(HttpStatusCode.NoContent);
        only = hidden["appearances"][0];
        (await admin.DeleteAsync(PathOf(only), VersionOf(only))).ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Two_people_cannot_delete_the_last_two_scenes_at_the_same_time()
    {
        var (ana, bia) = (await api.SignInAsync(), await api.SignInAsync());
        var title = await CreateTitleAsync(ana, "race-title");
        for (var round = 0; round < 5; round++)
        {
            var added = await api.AddDishAsync($"race-{round}", title.Id);
            var scenes = (await AddSceneAsync(ana, added.Id, Scene(title.Id, scene: "Another.")))["appearances"];

            var answers = await Task.WhenAll(
                ana.DeleteAsync(PathOf(scenes[0]), VersionOf(scenes[0])),
                bia.DeleteAsync(PathOf(scenes[1]), VersionOf(scenes[1])));

            Assert.Equal(
                [HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(answer => answer.Status).Order());
        }
    }

    [Fact]
    public async Task A_time_is_on_the_site_only_from_its_verification_until_it_changes()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "timing-title");
        var id = (await api.AddDishAsync("timing", title.Id)).Id;
        var unverified = (await admin.GetAsync($"/dishes/{id}"))["appearances"][0];
        var filled = (await admin.PutAsync(
            PathOf(unverified), VersionOf(unverified), Scene(title.Id, mediaVersion: "Blu-ray", startsAtSeconds: 60)))
            .ShouldBe(HttpStatusCode.OK)["appearances"][0];
        Assert.False((await PublicSceneAsync()).TryGetProperty("startsAtSeconds", out _));

        var verified = (await VerifyAsync(admin, filled)).ShouldBe(HttpStatusCode.OK)["appearances"][0];
        Assert.Equal("Verified", verified.GetProperty("timingStatus").GetString());
        Assert.InRange(
            verified.GetProperty("verifiedAt").GetDateTimeOffset(),
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Equal(60, (await PublicSceneAsync()).GetProperty("startsAtSeconds").GetInt32());
        var me = await admin.GetPublicAsync("/me/export");
        Assert.Equal(
            60, Assert.Single(me.GetProperty("verifiedTimings").EnumerateArray()).GetProperty("startsAtSeconds").GetInt32());
        Assert.DoesNotContain("verified", (await PublicSceneAsync()).GetRawText(), StringComparison.OrdinalIgnoreCase);

        var described = (await admin.PutAsync(
            PathOf(verified), VersionOf(verified), Scene(title.Id, scene: "New text", mediaVersion: "Blu-ray", startsAtSeconds: 60)))
            .ShouldBe(HttpStatusCode.OK)["appearances"][0];
        Assert.Equal("Verified", described.GetProperty("timingStatus").GetString());
        Assert.Equal(60, (await PublicSceneAsync()).GetProperty("startsAtSeconds").GetInt32());

        var moved = (await admin.PutAsync(
            PathOf(described), VersionOf(described), Scene(title.Id, scene: "New text", mediaVersion: "Blu-ray", startsAtSeconds: 61)))
            .ShouldBe(HttpStatusCode.OK)["appearances"][0];
        Assert.Equal("Unverified", moved.GetProperty("timingStatus").GetString());
        Assert.Equal(JsonValueKind.Null, moved.GetProperty("verifiedAt").ValueKind);
        Assert.False((await PublicSceneAsync()).TryGetProperty("startsAtSeconds", out _));

        async Task<JsonElement> PublicSceneAsync() => (await admin.GetPublicAsync("/dishes/timing")).GetProperty("appearances")[0];
    }

    [Fact]
    public async Task A_time_that_is_incomplete_or_not_the_one_seen_is_not_verified()
    {
        var admin = await api.SignInAsync();
        var title = await CreateTitleAsync(admin, "verify-title");
        var dish = await CreateDishAsync(admin, "verify");
        await AddSceneAsync(admin, dish.Id, Scene(title.Id, mediaVersion: "Blu-ray"));
        await AddSceneAsync(admin, dish.Id, Scene(title.Id, startsAtSeconds: 60));
        dish = await AddSceneAsync(admin, dish.Id, Scene(title.Id, mediaVersion: "Blu-ray", startsAtSeconds: 60));
        var scenes = dish["appearances"];

        (await VerifyAsync(admin, scenes[0])).ShouldFail(HttpStatusCode.Conflict, "invalid_state", "startsAtSeconds");
        (await VerifyAsync(admin, scenes[1])).ShouldFail(HttpStatusCode.Conflict, "invalid_state", "mediaVersion");
        (await admin.SendAsync(HttpMethod.Post, $"{PathOf(scenes[2])}/verify-timing"))
            .ShouldFail(HttpStatusCode.BadRequest, "invalid_request");

        var changed = (await admin.PutAsync(
            PathOf(scenes[2]), VersionOf(scenes[2]), Scene(title.Id, mediaVersion: "Blu-ray", startsAtSeconds: 61)))
            .ShouldBe(HttpStatusCode.OK);
        (await VerifyAsync(admin, scenes[2])).ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        await AssertUnchangedAsync(admin, changed);
    }

    [Fact]
    public async Task What_does_not_exist_is_not_found()
    {
        var admin = await api.SignInAsync();
        var id = Guid.NewGuid();

        foreach (var answer in new[]
        {
            await admin.GetAsync($"/dishes/{id}"),
            await admin.PutAsync($"/dishes/{id}", 1, Dish("missing")),
            await admin.DeleteAsync($"/dishes/{id}", 1),
            await admin.PostAsync($"/dishes/{id}/appearances", Scene(id)),
            await admin.PutAsync($"/appearances/{id}", 1, Scene(id)),
            await admin.DeleteAsync($"/appearances/{id}", 1),
            await admin.SendAsync(HttpMethod.Post, $"/appearances/{id}/verify-timing?version=1"),
        })
        {
            answer.ShouldFail(HttpStatusCode.NotFound, "not_found");
        }
    }

    private static object Dish(
        string slug, string name = "Sample", string illustration = "plate", string? searchTerms = null) =>
        new { slug, name, category = "Food", illustration, searchTerms };

    private static object Scene(
        Guid titleId,
        Guid? episodeId = null,
        string? scene = null,
        string? mediaVersion = null,
        int? startsAtSeconds = null) =>
        new { titleId, episodeId, scene, mediaVersion, startsAtSeconds };

    private static async Task<Answer> CreateTitleAsync(AdminClient admin, string slug, int episodes = 0)
    {
        var title = (await admin.PostAsync("/titles", new
        {
            slug,
            name = slug,
            originalName = (string?)null,
            type = "Series",
            isAnime = false,
            year = (int?)null,
        })).ShouldBe(HttpStatusCode.Created);
        for (var number = 1; number <= episodes; number++)
        {
            title = (await admin.PostAsync($"/titles/{title.Id}/episodes", new { season = 1, number }))
                .ShouldBe(HttpStatusCode.Created);
        }

        return title;
    }

    private static async Task<Answer> CreateDishAsync(AdminClient admin, string slug) =>
        (await admin.PostAsync("/dishes", Dish(slug))).ShouldBe(HttpStatusCode.Created);

    private static async Task<Answer> AddSceneAsync(AdminClient admin, Guid dishId, object scene) =>
        (await admin.PostAsync($"/dishes/{dishId}/appearances", scene)).ShouldBe(HttpStatusCode.Created);

    private static Task<Answer> VerifyAsync(AdminClient admin, JsonElement scene) =>
        admin.SendAsync(HttpMethod.Post, $"{PathOf(scene)}/verify-timing?version={VersionOf(scene)}");

    private static async Task AssertUnchangedAsync(AdminClient admin, Answer dish) =>
        Assert.Equal(dish.Body.GetRawText(), (await admin.GetAsync($"/dishes/{dish.Id}")).Body.GetRawText());

    private static Guid IdOf(JsonElement item) => item.GetProperty("id").GetGuid();

    private static uint VersionOf(JsonElement item) => item.GetProperty("version").GetUInt32();

    private static string PathOf(JsonElement scene) => $"/appearances/{IdOf(scene)}";
}
