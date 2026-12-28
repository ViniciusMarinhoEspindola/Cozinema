using System.Globalization;
using System.Threading.RateLimiting;
using Cozinema.Api.Accounts;

namespace Cozinema.Api.Http;

/// <summary>How much and how often an account can write. See docs/specs/accounts.md.</summary>
internal static class WriteLimits
{
    public const int PerMinute = 60;
    public const int MaxBodyBytes = 512 * 1024;

    public static void AddWriteLimits(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxBodyBytes);
        builder.Services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, Guid>(PartitionOf);
            options.OnRejected = async (context, _) =>
            {
                var wait = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var left) ? left : TimeSpan.FromMinutes(1);
                context.HttpContext.Response.Headers.RetryAfter =
                    Math.Max(1, Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                await Problems.Answer("rate_limited", StatusCodes.Status429TooManyRequests)
                    .ExecuteAsync(context.HttpContext);
            };
        });
    }

    // Who is not signed in cannot write, so there is no account to count.
    private static RateLimitPartition<Guid> PartitionOf(HttpContext context) =>
        Writes.Is(context.Request) && context.User.Identity?.IsAuthenticated == true
            ? RateLimitPartition.GetFixedWindowLimiter(
                Session.UserIdOf(context.User),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PerMinute, Window = TimeSpan.FromMinutes(1) })
            : RateLimitPartition.GetNoLimiter(Guid.Empty);
}
