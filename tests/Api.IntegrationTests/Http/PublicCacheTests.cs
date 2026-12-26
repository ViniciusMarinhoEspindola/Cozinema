using System.Net;
using Cozinema.Api.IntegrationTests.Catalog;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class PublicCacheTests(CatalogApi api) : IClassFixture<CatalogApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_public_read_has_an_etag_and_answers_304_when_it_did_not_change()
    {
        string[] paths = ["/api/v1/titles/aurora", "/api/v1/dishes/pie", "/api/v1/search", $"/api/v1/recipes/{api.Recipes["Classic"]}"];
        foreach (var path in paths)
        {
            using var first = await SendAsync(path);
            var etag = first.Headers.ETag;
            Assert.NotNull(etag);
            Assert.True(first.Headers.CacheControl is { Public: true, NoCache: true });

            using var second = await SendAsync(path, $"\"other\", W/{etag}");

            Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
            Assert.Equal(etag, second.Headers.ETag);
            Assert.Empty(await second.Content.ReadAsByteArrayAsync(Cancellation));
        }
    }

    [Theory]
    [InlineData("\"other\"")]
    [InlineData("not an etag")]
    public async Task Another_etag_gets_the_whole_content(string etag)
    {
        using var response = await SendAsync("/api/v1/dishes/pie", etag);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync(Cancellation));
    }

    [Fact]
    public async Task Different_content_has_a_different_etag()
    {
        using var pie = await SendAsync("/api/v1/dishes/pie");
        using var soup = await SendAsync("/api/v1/dishes/soup");

        Assert.NotEqual(pie.Headers.ETag, soup.Headers.ETag);
    }

    [Theory]
    [InlineData("/api/v1/dishes/unknown", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/titles/aurora?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/titles/aurora?page=abc", HttpStatusCode.BadRequest)]
    public async Task An_error_is_never_stored_nor_becomes_304(string path, HttpStatusCode status)
    {
        using var response = await SendAsync(path, "*");

        Assert.Equal(status, response.StatusCode);
        Assert.Null(response.Headers.ETag);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }

    private async Task<HttpResponseMessage> SendAsync(string path, string? ifNoneMatch = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (ifNoneMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
        }

        return await api.Client.SendAsync(request, Cancellation);
    }
}
