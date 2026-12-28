using System.Net;
using System.Text.Json;

namespace Cozinema.Api.IntegrationTests.CatalogAdmin;

public sealed class TitleAdminTests(AdminApi api) : IClassFixture<AdminApi>
{
    [Fact]
    public async Task A_title_is_created_read_changed_and_deleted()
    {
        var admin = await api.SignInAsync();

        var created = (await admin.PostAsync("/titles", Title("complete", name: " Complete "))).ShouldBe(HttpStatusCode.Created);
        Assert.Equal($"/api/v1/admin/titles/{created.Id}", created.Location);
        Assert.Equal("Complete", created["name"].GetString());
        Assert.False(created["isVisible"].GetBoolean());
        Assert.Equal(created.Body.GetRawText(), (await admin.GetAsync($"/titles/{created.Id}")).Body.GetRawText());

        var changed = (await admin.PutAsync($"/titles/{created.Id}", created.Version, new
        {
            slug = "complete-movie",
            name = "Complete movie",
            originalName = "Ōrora",
            type = "Movie",
            isAnime = true,
            year = 2001,
        })).ShouldBe(HttpStatusCode.OK);
        Assert.NotEqual(created.Version, changed.Version);
        Assert.Equal(
            ("complete-movie", "Complete movie", "Ōrora", "Movie", true, 2001),
            (changed["slug"].GetString(), changed["name"].GetString(), changed["originalName"].GetString(),
                changed["type"].GetString(), changed["isAnime"].GetBoolean(), changed["year"].GetInt32()));

        (await admin.DeleteAsync($"/titles/{created.Id}", changed.Version)).ShouldBe(HttpStatusCode.NoContent);
        (await admin.GetAsync($"/titles/{created.Id}")).ShouldFail(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Episodes_are_added_changed_and_deleted_in_order()
    {
        var admin = await api.SignInAsync();
        var title = await CreateAsync(admin, "episodes");

        await AddEpisodeAsync(admin, title.Id, 2, 1);
        var two = await AddEpisodeAsync(admin, title.Id, 1, 7);
        Assert.Equal([(1, 7), (2, 1)], EpisodesOf(two));

        var first = two["episodes"][0];
        var changed = (await admin.PutAsync($"/episodes/{IdOf(first)}", VersionOf(first), new { season = 3, number = 1 }))
            .ShouldBe(HttpStatusCode.OK);
        Assert.Equal([(2, 1), (3, 1)], EpisodesOf(changed));

        var last = changed["episodes"][1];
        (await admin.DeleteAsync($"/episodes/{IdOf(last)}", VersionOf(last))).ShouldBe(HttpStatusCode.NoContent);
        Assert.Equal([(2, 1)], EpisodesOf(await admin.GetAsync($"/titles/{title.Id}")));
    }

    [Fact]
    public async Task The_list_has_pages_and_finds_by_part_of_the_name()
    {
        var admin = await api.SignInAsync();
        foreach (var (slug, name) in new[] { ("list-c", "Lista zebra"), ("list-a", "Lista água"), ("list-b", "Lista b 100%") })
        {
            (await admin.PostAsync("/titles", Title(slug, name))).ShouldBe(HttpStatusCode.Created);
        }

        await AssertListAsync("?q=LISTA&pageSize=2", 3, ["Lista água", "Lista b 100%"]);
        await AssertListAsync("?q=lista&pageSize=2&page=2", 3, ["Lista zebra"]);
        await AssertListAsync("?q=sta%20agua", 1, ["Lista água"]);
        await AssertListAsync("?q=%25", 1, ["Lista b 100%"]);
        Assert.True((await admin.GetAsync("/titles?q=%20"))["total"].GetInt32() >= 3);

        (await admin.GetAsync("/titles?page=0&pageSize=51")).ShouldFail(
            HttpStatusCode.BadRequest, "invalid_request", "page", "pageSize");
        (await admin.GetAsync($"/titles?q={new string('a', 101)}")).ShouldFail(
            HttpStatusCode.BadRequest, "invalid_request", "q");
        (await admin.GetAsync("/titles?q=a%00b")).ShouldFail(HttpStatusCode.BadRequest, "invalid_request", "q");

        async Task AssertListAsync(string query, int total, string[] names)
        {
            var list = (await admin.GetAsync($"/titles{query}")).ShouldBe(HttpStatusCode.OK);
            Assert.Equal(names, list["items"].EnumerateArray().Select(item => item.GetProperty("name").GetString()));
            Assert.Equal(total, list["total"].GetInt32());
        }
    }

    [Fact]
    public async Task An_invalid_field_is_named_and_nothing_is_saved()
    {
        var admin = await api.SignInAsync();
        var title = await AddEpisodeAsync(admin, (await CreateAsync(admin, "invalid")).Id, 1, 1);
        var episode = title["episodes"][0];

        await RefusedAsync(Title("Not a slug"), "slug");
        await RefusedAsync(Title("new", name: " "), "name");
        await RefusedAsync(Title("new", name: "a\0b"), "name");
        await RefusedAsync(Title("new", originalName: new string('a', 201)), "originalName");
        await RefusedAsync(Title("new", year: 1800), "year");
        foreach (var (season, number, field) in new[] { (0, 1, "season"), (1, 0, "number") })
        {
            (await admin.PostAsync($"/titles/{title.Id}/episodes", new { season, number }))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
            (await admin.PutAsync($"/episodes/{IdOf(episode)}", VersionOf(episode), new { season, number }))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
        }

        await AssertUnchangedAsync(admin, title);

        async Task RefusedAsync(object body, string field)
        {
            (await admin.PostAsync("/titles", body)).ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
            (await admin.PutAsync($"/titles/{title.Id}", title.Version, body))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request", field);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"slug":"json","name":"A","originalName":null,"type":"Movie","isAnime":false}""")]
    [InlineData("""{"slug":"json","name":null,"originalName":null,"type":"Movie","isAnime":false,"year":null}""")]
    [InlineData("""{"slug":"json","name":"\ud800","originalName":null,"type":"Movie","isAnime":false,"year":null}""")]
    [InlineData("""{"slug":"json","name":"A","originalName":null,"type":1,"isAnime":false,"year":null}""")]
    [InlineData("""{"slug":"json","name":"A","originalName":null,"type":"1","isAnime":false,"year":null}""")]
    [InlineData("""{"slug":"json","name":"A","originalName":null,"type":"Play","isAnime":false,"year":null}""")]
    [InlineData("""{"slug":"json","name":"A","originalName":null,"type":"Movie","isAnime":false,"year":"2001"}""")]
    [InlineData("""{"slug":"json","name":"A","originalName":null,"type":"Movie","isAnime":false,"year":99999999999}""")]
    public async Task A_body_that_is_incomplete_or_of_another_type_is_refused(string body)
    {
        var admin = await api.SignInAsync();

        (await admin.PostAsync("/titles", body)).ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
    }

    [Fact]
    public async Task A_change_without_the_version_is_refused()
    {
        var admin = await api.SignInAsync();
        var title = await CreateAsync(admin, "no-version");

        foreach (var query in new[] { "", "?version=", "?version=-1", "?version=a" })
        {
            (await admin.SendAsync(HttpMethod.Put, $"/titles/{title.Id}{query}", Title("other")))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
            (await admin.SendAsync(HttpMethod.Delete, $"/titles/{title.Id}{query}"))
                .ShouldFail(HttpStatusCode.BadRequest, "invalid_request");
        }

        await AssertUnchangedAsync(admin, title);
    }

    [Fact]
    public async Task The_second_of_two_edits_is_refused()
    {
        var (ana, bia) = (await api.SignInAsync(), await api.SignInAsync());
        var title = await AddEpisodeAsync(ana, (await CreateAsync(ana, "conflict")).Id, 1, 1);
        var episode = title["episodes"][0];
        (await ana.PutAsync($"/titles/{title.Id}", title.Version, Title("conflict", "By Ana"))).ShouldBe(HttpStatusCode.OK);
        var saved = (await ana.PutAsync($"/episodes/{IdOf(episode)}", VersionOf(episode), new { season = 1, number = 2 }))
            .ShouldBe(HttpStatusCode.OK);

        (await bia.PutAsync($"/titles/{title.Id}", title.Version, Title("conflict", "By Bia"))).ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await bia.DeleteAsync($"/titles/{title.Id}", title.Version)).ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await bia.PutAsync($"/episodes/{IdOf(episode)}", VersionOf(episode), new { season = 9, number = 9 }))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");
        (await bia.DeleteAsync($"/episodes/{IdOf(episode)}", VersionOf(episode)))
            .ShouldFail(HttpStatusCode.Conflict, "edit_conflict");

        await AssertUnchangedAsync(ana, saved);
    }

    [Fact]
    public async Task What_already_exists_is_not_repeated()
    {
        var admin = await api.SignInAsync();
        await CreateAsync(admin, "taken");
        var other = await CreateAsync(admin, "free");
        await AddEpisodeAsync(admin, other.Id, 1, 1);
        other = await AddEpisodeAsync(admin, other.Id, 1, 2);
        var last = other["episodes"][1];

        (await admin.PostAsync("/titles", Title("taken"))).ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PutAsync($"/titles/{other.Id}", other.Version, Title("taken")))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PostAsync($"/titles/{other.Id}/episodes", new { season = 1, number = 1 }))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");
        (await admin.PutAsync($"/episodes/{IdOf(last)}", VersionOf(last), new { season = 1, number = 1 }))
            .ShouldFail(HttpStatusCode.Conflict, "already_exists");

        await AssertUnchangedAsync(admin, other);
    }

    [Fact]
    public async Task The_slug_is_locked_only_while_the_title_is_on_the_site()
    {
        var admin = await api.SignInAsync();
        var title = await CreateAsync(admin, "locked");
        await api.AddDishAsync("locked-dish-without-recipe", title.Id, published: false);
        title = (await admin.PutAsync($"/titles/{title.Id}", title.Version, Title("locked-now"))).ShouldBe(HttpStatusCode.OK);

        await api.AddDishAsync("locked-dish", title.Id);

        (await admin.PutAsync($"/titles/{title.Id}", title.Version, Title("another")))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state", "slug");
        var renamed = (await admin.PutAsync($"/titles/{title.Id}", title.Version, Title("locked-now", "New name")))
            .ShouldBe(HttpStatusCode.OK);
        Assert.True(renamed["isVisible"].GetBoolean());
        Assert.Equal("New name", renamed["name"].GetString());
    }

    [Fact]
    public async Task Only_a_series_has_episodes()
    {
        var admin = await api.SignInAsync();
        var series = await AddEpisodeAsync(admin, (await CreateAsync(admin, "series")).Id, 1, 1);
        var movie = (await admin.PostAsync("/titles", Title("movie", type: "Movie"))).ShouldBe(HttpStatusCode.Created);

        (await admin.PutAsync($"/titles/{series.Id}", series.Version, Title("series", type: "Movie")))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state", "type");
        (await admin.PostAsync($"/titles/{movie.Id}/episodes", new { season = 1, number = 1 }))
            .ShouldFail(HttpStatusCode.Conflict, "invalid_state");

        await AssertUnchangedAsync(admin, series);
        await AssertUnchangedAsync(admin, movie);
    }

    [Fact]
    public async Task A_title_or_episode_in_use_is_not_deleted()
    {
        var admin = await api.SignInAsync();
        var series = await AddEpisodeAsync(admin, (await CreateAsync(admin, "used-series")).Id, 1, 1);
        var movie = (await admin.PostAsync("/titles", Title("used-movie", type: "Movie"))).ShouldBe(HttpStatusCode.Created);

        // Nobody sees this dish yet, and it counts all the same.
        await api.AddDishAsync("used-in-movie", movie.Id, published: false);
        await api.AddDishAsync("used-in-episode", series.Id, IdOf(series["episodes"][0]), published: false);

        (await admin.DeleteAsync($"/titles/{series.Id}", series.Version)).ShouldFail(HttpStatusCode.Conflict, "in_use");
        (await admin.DeleteAsync($"/titles/{movie.Id}", movie.Version)).ShouldFail(HttpStatusCode.Conflict, "in_use");
        (await admin.DeleteAsync($"/episodes/{IdOf(series["episodes"][0])}", VersionOf(series["episodes"][0])))
            .ShouldFail(HttpStatusCode.Conflict, "in_use");

        await AssertUnchangedAsync(admin, series);
        await AssertUnchangedAsync(admin, movie);
    }

    [Fact]
    public async Task What_does_not_exist_is_not_found()
    {
        var admin = await api.SignInAsync();
        var id = Guid.NewGuid();

        foreach (var answer in new[]
        {
            await admin.GetAsync($"/titles/{id}"),
            await admin.PutAsync($"/titles/{id}", 1, Title("missing")),
            await admin.DeleteAsync($"/titles/{id}", 1),
            await admin.PostAsync($"/titles/{id}/episodes", new { season = 1, number = 1 }),
            await admin.PutAsync($"/episodes/{id}", 1, new { season = 1, number = 1 }),
            await admin.DeleteAsync($"/episodes/{id}", 1),
            await admin.GetAsync("/titles/not-an-id"),
        })
        {
            answer.ShouldFail(HttpStatusCode.NotFound, "not_found");
        }
    }

    private static object Title(
        string slug, string name = "Aurora", string? originalName = null, string type = "Series", int? year = null) =>
        new { slug, name, originalName, type, isAnime = false, year };

    private static async Task<Answer> CreateAsync(AdminClient admin, string slug) =>
        (await admin.PostAsync("/titles", Title(slug))).ShouldBe(HttpStatusCode.Created);

    private static async Task<Answer> AddEpisodeAsync(AdminClient admin, Guid titleId, int season, int number) =>
        (await admin.PostAsync($"/titles/{titleId}/episodes", new { season, number })).ShouldBe(HttpStatusCode.Created);

    private static async Task AssertUnchangedAsync(AdminClient admin, Answer title) =>
        Assert.Equal(title.Body.GetRawText(), (await admin.GetAsync($"/titles/{title.Id}")).Body.GetRawText());

    private static Guid IdOf(JsonElement item) => item.GetProperty("id").GetGuid();

    private static uint VersionOf(JsonElement item) => item.GetProperty("version").GetUInt32();

    private static IEnumerable<(int Season, int Number)> EpisodesOf(Answer title) =>
        title["episodes"].EnumerateArray()
            .Select(episode => (episode.GetProperty("season").GetInt32(), episode.GetProperty("number").GetInt32()));
}
