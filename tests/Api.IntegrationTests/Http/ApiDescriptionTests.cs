using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class ApiDescriptionTests(PostgresFixture postgres)
{
    private const string Path = "/openapi/v1.json";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Is_not_served_in_production()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        using var response = await api.CreateClient().GetAsync(Path, Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Says_what_the_api_really_answers()
    {
        await using var api = new ApiFactory(postgres.ConnectionString, "Development");

        var document = await api.CreateClient().GetFromJsonAsync<JsonElement>(Path, Cancellation);

        Assert.Equal(
            [
                "/api/v1/admin/appearances/{id}",
                "/api/v1/admin/appearances/{id}/verify-timing",
                "/api/v1/admin/dishes",
                "/api/v1/admin/dishes/{id}",
                "/api/v1/admin/dishes/{id}/appearances",
                "/api/v1/admin/episodes/{id}",
                "/api/v1/admin/ingredients",
                "/api/v1/admin/ingredients/{id}",
                "/api/v1/admin/recipes",
                "/api/v1/admin/recipes/{id}",
                "/api/v1/admin/recipes/{id}/archive",
                "/api/v1/admin/recipes/{id}/draft",
                "/api/v1/admin/recipes/{id}/publish",
                "/api/v1/admin/titles",
                "/api/v1/admin/titles/{id}",
                "/api/v1/admin/titles/{id}/episodes",
                "/api/v1/auth/login",
                "/api/v1/auth/logout",
                "/api/v1/dishes/{slug}",
                "/api/v1/me",
                "/api/v1/me/export",
                "/api/v1/recipes/{id}",
                "/api/v1/search",
                "/api/v1/titles/{slug}",
            ],
            document.GetProperty("paths").EnumerateObject().Select(path => path.Name).Order(StringComparer.Ordinal));

        var schemas = document.GetProperty("components").GetProperty("schemas");
        Assert.DoesNotContain("startsAtSeconds", Required("AppearanceDetails"));
        Assert.Contains("season", Required("AppearanceDetails"));
        Assert.Equal(["code", "traceId"], Required("ProblemDetails"));
        Assert.All(
            schemas.GetProperty("Unit").GetProperty("enum").EnumerateArray(),
            value => Assert.Equal(JsonValueKind.String, value.ValueKind));
        Assert.Equal(
            "integer", schemas.GetProperty("SearchResults").GetProperty("properties").GetProperty("total").GetProperty("type").GetString());

        IEnumerable<string?> Required(string schema) =>
            schemas.GetProperty(schema).GetProperty("required").EnumerateArray().Select(name => name.GetString()).Order();
    }
}
