using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Cozinema.Api.IntegrationTests.Accounts;

/// <summary>Answers what the API asks Google, with the same checks that Google makes.</summary>
internal sealed class FakeGoogle : HttpMessageHandler
{
    public const string ClientId = "client-id";
    public const string ClientSecret = "client-secret";
    private const string Issuer = "https://accounts.google.com";

    private static readonly RsaSecurityKey PublishedKey = CreateKey();
    private static readonly RsaSecurityKey OtherKey = CreateKey();

    private Uri? _authorization;

    public bool IsDown { get; set; }

    public bool SignsWithAnotherKey { get; set; }

    /// <summary>Claims that replace the ones of the token. A null value removes the claim.</summary>
    public Dictionary<string, object?> Claims { get; } = new()
    {
        ["sub"] = "google-ana",
        ["email"] = "ana@example.com",
        ["email_verified"] = true,
        ["name"] = "Ana",
    };

    /// <summary>What Google does when the person accepts: goes back to the API with a code.</summary>
    public Uri Accept(Uri authorization)
    {
        Assert.Equal("accounts.google.com", authorization.Host);
        _authorization = authorization;
        return new Uri($"{Query("redirect_uri")}?code=the-code&state={Uri.EscapeDataString(Query("state"))}");
    }

    public Uri Refuse(Uri authorization)
    {
        _authorization = authorization;
        return new Uri($"{Query("redirect_uri")}?error=access_denied&state={Uri.EscapeDataString(Query("state"))}");
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (IsDown)
        {
            throw new HttpRequestException("Google is down.");
        }

        return request.RequestUri!.AbsolutePath switch
        {
            "/.well-known/openid-configuration" => Json(new Dictionary<string, object>
            {
                ["issuer"] = Issuer,
                ["authorization_endpoint"] = $"{Issuer}/o/oauth2/v2/auth",
                ["token_endpoint"] = "https://oauth2.googleapis.com/token",
                ["jwks_uri"] = "https://www.googleapis.com/oauth2/v3/certs",
            }),
            "/oauth2/v3/certs" => Json(new { keys = new[] { PublicKey() } }),
            "/token" => Json(await ExchangeAsync(request, cancellationToken)),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private async Task<object> ExchangeAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
        Assert.Equal("the-code", form["code"]);
        Assert.Equal((ClientId, ClientSecret), (form["client_id"].ToString(), form["client_secret"].ToString()));
        Assert.Equal(Query("redirect_uri"), form["redirect_uri"]);
        Assert.Equal("S256", Query("code_challenge_method"));
        Assert.Equal(
            Query("code_challenge"),
            Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString()))));

        var claims = new Dictionary<string, object?>(Claims);
        claims.TryAdd("nonce", Query("nonce"));
        claims.TryAdd("aud", ClientId);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Claims = claims.Where(claim => claim.Value is not null).ToDictionary(claim => claim.Key, claim => claim.Value!),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(
                SignsWithAnotherKey ? OtherKey : PublishedKey, SecurityAlgorithms.RsaSha256),
        });
        return new { access_token = "unused", token_type = "Bearer", expires_in = 300, id_token = token };
    }

    private string Query(string name) =>
        QueryHelpers.ParseQuery(_authorization!.Query)[name].ToString();

    // RSA only creates its key when first used, and tests in parallel could get different ones.
    private static RsaSecurityKey CreateKey()
    {
        using var rsa = RSA.Create(2048);
        return new RsaSecurityKey(RSA.Create(rsa.ExportParameters(includePrivateParameters: true))) { KeyId = "published" };
    }

    private static object PublicKey()
    {
        var key = PublishedKey.Rsa.ExportParameters(includePrivateParameters: false);
        return new
        {
            kty = "RSA",
            use = "sig",
            alg = "RS256",
            kid = PublishedKey.KeyId,
            n = Base64UrlEncoder.Encode(key.Modulus),
            e = Base64UrlEncoder.Encode(key.Exponent),
        };
    }

    private static HttpResponseMessage Json(object content) => new() { Content = JsonContent.Create(content) };
}
