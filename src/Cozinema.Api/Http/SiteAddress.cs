namespace Cozinema.Api.Http;

/// <summary>
/// Public address of the site, the only one that browsers use. It comes from the configuration and never
/// from the request, whose headers anyone can write.
/// </summary>
internal sealed class SiteAddress
{
    public const string Setting = "Site:Url";

    private SiteAddress(string origin) => Origin = origin;

    /// <summary>Scheme, host and port, as in the "Origin" header.</summary>
    public string Origin { get; }

    public static SiteAddress From(IConfiguration configuration) =>
        Uri.TryCreate(configuration[Setting], UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
            ? new SiteAddress(url.GetLeftPart(UriPartial.Authority))
            : throw new InvalidOperationException($"'{Setting}' needs the public address of the site.");
}
