using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class LoginByDefaultTests(PostgresFixture postgres)
{
    // A new public route is a decision: add it here only when anyone may call it.
    private static readonly string[] PublicRoutes =
    [
        "/api/v1/auth/login",
        "/api/v1/dishes/{slug}",
        "/api/v1/recipes/{id:guid}",
        "/api/v1/search",
        "/api/v1/titles/{slug}",
        "/health/live",
        "/health/ready",
        "{*path}",
    ];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_the_expected_routes_are_public()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        var endpoints = api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        Assert.Equal(
            PublicRoutes,
            endpoints
                .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                .Select(endpoint => endpoint.RoutePattern.RawText!)
                .Order(StringComparer.Ordinal));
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
}
