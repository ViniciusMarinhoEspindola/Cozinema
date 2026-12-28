using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class SameOriginWritesTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("POST", null)]
    [InlineData("POST", "null")]
    [InlineData("POST", "https://evil.test")]
    [InlineData("POST", "http://cozinema.test")]
    [InlineData("POST", "https://cozinema.test:8443")]
    [InlineData("POST", "https://cozinema.test.evil.test")]
    [InlineData("PUT", "https://evil.test")]
    [InlineData("PATCH", "https://evil.test")]
    [InlineData("DELETE", "https://evil.test")]
    public async Task A_write_from_another_site_is_refused_in_any_address(string method, string? origin)
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        using var response = await SendAsync(api, method, origin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal("cross_site_request", problem.GetProperty("code").GetString());
        Assert.NotEmpty(problem.GetProperty("traceId").GetString()!);
    }

    [Theory]
    [InlineData("POST", ApiFactory.SiteUrl)]
    [InlineData("GET", null)]
    [InlineData("GET", "https://evil.test")]
    public async Task A_write_from_the_site_and_any_read_go_on(string method, string? origin)
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        using var response = await SendAsync(api, method, origin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("cozinema.test")]
    [InlineData("ftp://cozinema.test")]
    public void The_api_does_not_start_without_the_address_of_the_site(string? url)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Database"] = postgres.ConnectionString;
        builder.Configuration["Site:Url"] = url;

        var error = Assert.Throws<InvalidOperationException>(builder.AddApi);

        Assert.Contains("Site:Url", error.Message, StringComparison.Ordinal);
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiFactory api, string method, string? origin)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/v1/unknown");
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        return await api.CreateClient().SendAsync(request, Cancellation);
    }
}
