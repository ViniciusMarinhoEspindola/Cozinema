using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Cozinema.Api.Http;
using Cozinema.Api.IntegrationTests.Accounts;
using Microsoft.AspNetCore.Builder;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class WriteLimitsTests(PostgresFixture postgres)
{
    private const string WritePath = "/test/write";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Writes_have_a_limit_for_each_account()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = await LoginApi.StartAsync(
            database.ApiConnectionString, map: app => app.MapPost(WritePath, () => "written"));
        var ana = api.CreateBrowser();
        using var anaLogin = await api.LoginAsync(ana);
        api.Google.Claims["sub"] = "google-bia";
        api.Google.Claims["email"] = "bia@example.com";
        var bia = api.CreateBrowser();
        using var biaLogin = await api.LoginAsync(bia);

        for (var write = 0; write < WriteLimits.PerMinute; write++)
        {
            using var allowed = await ana.PostAsync(WritePath, null, Cancellation);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var refused = await ana.PostAsync(WritePath, null, Cancellation);
        await AssertProblemAsync(refused, HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);

        using var read = await ana.GetAsync("/api/v1/me", Cancellation);
        using var other = await bia.PostAsync(WritePath, null, Cancellation);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    /// <summary>The server refuses it, so this needs the real one.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_body_has_a_maximum_size(bool sizeIsHidden)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["urls"] = "http://127.0.0.1:0";
        builder.Configuration["ConnectionStrings:Database"] = postgres.ConnectionString;
        builder.Configuration["Site:Url"] = ApiFactory.SiteUrl;
        builder.AddApi();
        await using var app = builder.Build();
        app.UseApi();
        app.MapPost(WritePath, (string[] texts) => texts.Length).AllowAnonymous();
        await app.StartAsync(Cancellation);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Add("Origin", ApiFactory.SiteUrl);

        // Without the size in advance, the marks between the parts of the body also count.
        using var largest = await SendAsync(WriteLimits.MaxBodyBytes - (sizeIsHidden ? 1024 : 0));
        using var tooLarge = await SendAsync(WriteLimits.MaxBodyBytes + 1);

        Assert.Equal(HttpStatusCode.OK, largest.StatusCode);
        await AssertProblemAsync(tooLarge, HttpStatusCode.RequestEntityTooLarge, "payload_too_large");

        async Task<HttpResponseMessage> SendAsync(int size)
        {
            var body = $"[\"{new string('a', size - 4)}\"]";
            using var request = new HttpRequestMessage(HttpMethod.Post, WritePath)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            request.Headers.TransferEncodingChunked = sizeIsHidden;
            return await client.SendAsync(request, Cancellation);
        }
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.NotEmpty(problem.GetProperty("traceId").GetString()!);
    }
}
