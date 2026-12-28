using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cozinema.Api.IntegrationTests.Accounts;
using Cozinema.Application.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class LoginByDefaultTests(PostgresFixture postgres)
{
    private const string Public = "public";
    private const string Member = "any account";
    private const string ManageCatalog = nameof(Capability.ManageCatalog);

    // Every route is here. A new one is a decision about who may call it: use Public only when anyone may, and
    // the name of the capability when a login is not enough.
    private static readonly Dictionary<string, string> ExpectedAccess = new()
    {
        ["GET /api/v1/auth/login"] = Public,
        ["POST /api/v1/auth/logout"] = Member,
        ["GET /api/v1/me"] = Member,
        ["DELETE /api/v1/me"] = Member,
        ["GET /api/v1/me/export"] = Member,
        ["GET /api/v1/dishes/{slug}"] = Public,
        ["GET /api/v1/recipes/{id:guid}"] = Public,
        ["GET /api/v1/search"] = Public,
        ["GET /api/v1/titles/{slug}"] = Public,
        ["GET /api/v1/admin/titles"] = ManageCatalog,
        ["POST /api/v1/admin/titles"] = ManageCatalog,
        ["GET /api/v1/admin/titles/{id:guid}"] = ManageCatalog,
        ["PUT /api/v1/admin/titles/{id:guid}"] = ManageCatalog,
        ["DELETE /api/v1/admin/titles/{id:guid}"] = ManageCatalog,
        ["POST /api/v1/admin/titles/{id:guid}/episodes"] = ManageCatalog,
        ["PUT /api/v1/admin/episodes/{id:guid}"] = ManageCatalog,
        ["DELETE /api/v1/admin/episodes/{id:guid}"] = ManageCatalog,
        ["GET /api/v1/admin/ingredients"] = ManageCatalog,
        ["POST /api/v1/admin/ingredients"] = ManageCatalog,
        ["GET /api/v1/admin/ingredients/{id:guid}"] = ManageCatalog,
        ["PUT /api/v1/admin/ingredients/{id:guid}"] = ManageCatalog,
        ["DELETE /api/v1/admin/ingredients/{id:guid}"] = ManageCatalog,
        ["GET /api/v1/admin/dishes"] = ManageCatalog,
        ["POST /api/v1/admin/dishes"] = ManageCatalog,
        ["GET /api/v1/admin/dishes/{id:guid}"] = ManageCatalog,
        ["PUT /api/v1/admin/dishes/{id:guid}"] = ManageCatalog,
        ["DELETE /api/v1/admin/dishes/{id:guid}"] = ManageCatalog,
        ["POST /api/v1/admin/dishes/{id:guid}/appearances"] = ManageCatalog,
        ["PUT /api/v1/admin/appearances/{id:guid}"] = ManageCatalog,
        ["DELETE /api/v1/admin/appearances/{id:guid}"] = ManageCatalog,
        ["POST /api/v1/admin/appearances/{id:guid}/verify-timing"] = ManageCatalog,
        ["GET /api/v1/admin/recipes"] = ManageCatalog,
        ["POST /api/v1/admin/recipes"] = ManageCatalog,
        ["GET /api/v1/admin/recipes/{id:guid}"] = ManageCatalog,
        ["POST /api/v1/admin/recipes/{id:guid}/draft"] = ManageCatalog,
        ["PUT /api/v1/admin/recipes/{id:guid}/draft"] = ManageCatalog,
        ["DELETE /api/v1/admin/recipes/{id:guid}/draft"] = ManageCatalog,
        ["POST /api/v1/admin/recipes/{id:guid}/publish"] = ManageCatalog,
        ["POST /api/v1/admin/recipes/{id:guid}/archive"] = ManageCatalog,
        ["* /health/live"] = Public,
        ["* /health/ready"] = Public,
        ["* {*path}"] = Public,
    };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_route_has_the_expected_access()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        var access = RoutesOf(api).ToDictionary(route => route.Name, route => AccessOf(route.Endpoint));

        Assert.Equal(
            ExpectedAccess.Select(route => $"{route.Key}: {route.Value}").Order(StringComparer.Ordinal),
            access.Select(route => $"{route.Key}: {route.Value}").Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_visitor_is_refused_in_every_route_that_is_not_public()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", ApiFactory.SiteUrl);

        foreach (var (name, endpoint) in RoutesOf(api).Where(route => AccessOf(route.Endpoint) != Public))
        {
            using var response = await CallAsync(client, name, endpoint);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{name}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task A_member_is_refused_in_every_route_that_needs_a_capability()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var routes = new ApiFactory(database.ApiConnectionString);
        await using var api = await LoginApi.StartAsync(database.ApiConnectionString);
        var member = api.CreateBrowser();
        using var login = await api.LoginAsync(member);

        var restricted = RoutesOf(routes).Where(route => AccessOf(route.Endpoint) is not (Public or Member)).ToList();
        Assert.NotEmpty(restricted);
        foreach (var (name, endpoint) in restricted)
        {
            using var response = await CallAsync(member, name, endpoint);

            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{name}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task An_endpoint_that_says_nothing_about_access_needs_a_login()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["ConnectionStrings:Database"] = postgres.ConnectionString;
        builder.Configuration["Site:Url"] = ApiFactory.SiteUrl;
        builder.AddApi();
        await using var app = builder.Build();
        app.UseApi();
        app.MapGet("/unmarked", () => "private");
        await app.StartAsync(Cancellation);

        using var response = await app.GetTestClient().GetAsync("/unmarked", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal("unauthenticated", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_address_or_method_that_does_not_exist_is_not_found()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);
        var client = api.CreateClient();

        client.DefaultRequestHeaders.Add("Origin", ApiFactory.SiteUrl);

        using var unknown = await client.GetAsync("/api/v1/unknown.txt", Cancellation);
        using var method = await client.PostAsync("/api/v1/dishes/pie", null, Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, method.StatusCode);
    }

    private static async Task<HttpResponseMessage> CallAsync(HttpClient client, string name, RouteEndpoint endpoint)
    {
        var path = Regex.Replace(endpoint.RoutePattern.RawText!, @"\{[^}]*\}", Guid.Empty.ToString());
        using var request = new HttpRequestMessage(new HttpMethod(name.Split(' ')[0]), path);

        // A route that reads a body only exists for who sends JSON.
        request.Content = request.Method == HttpMethod.Get ? null : JsonContent.Create(new { });
        return await client.SendAsync(request, Cancellation);
    }

    private static IEnumerable<(string Name, RouteEndpoint Endpoint)> RoutesOf(ApiFactory api) =>
        from endpoint in api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
        from method in endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods is { Count: > 0 } methods ? methods : ["*"]
        select ($"{method} {endpoint.RoutePattern.RawText}", endpoint);

    private static string AccessOf(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null ? Public
        : endpoint.Metadata.OfType<Capability>().Select(capability => capability.ToString()).SingleOrDefault() ?? Member;
}
