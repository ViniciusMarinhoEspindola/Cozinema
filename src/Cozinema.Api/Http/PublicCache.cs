using System.Security.Cryptography;
using Microsoft.Net.Http.Headers;

namespace Cozinema.Api.Http;

/// <summary>Marks an endpoint whose answer is the same for everybody, so it can be cached.</summary>
internal sealed class PublicCacheMetadata;

/// <summary>
/// Adds an ETag to marked endpoints and answers 304 when the client already has the content.
/// Everything else is never stored.
/// </summary>
internal sealed class PublicCacheMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (context.GetEndpoint()?.Metadata.GetMetadata<PublicCacheMetadata>() is null)
        {
            await next(context);
            return;
        }

        var original = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        if (context.Response.StatusCode == StatusCodes.Status200OK)
        {
            var hash = SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
            var etag = new EntityTagHeaderValue($"\"{Convert.ToHexStringLower(hash)}\"");
            context.Response.Headers.ETag = etag.ToString();

            // It can be stored, but the client asks if it is still valid before using it.
            context.Response.Headers.CacheControl = "public, no-cache";

            if (Matches(context.Request, etag))
            {
                context.Response.StatusCode = StatusCodes.Status304NotModified;
                context.Response.ContentType = null;
                context.Response.ContentLength = null;
                return;
            }
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(original, context.RequestAborted);
    }

    private static bool Matches(HttpRequest request, EntityTagHeaderValue etag) =>
        request.GetTypedHeaders().IfNoneMatch.Any(candidate =>
            candidate.Equals(EntityTagHeaderValue.Any) || candidate.Compare(etag, useStrongComparison: false));
}
