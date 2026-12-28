using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Cozinema.Api.IntegrationTests;

public sealed class ApiFactory(string connectionString, string environment = "Production") : WebApplicationFactory<Program>
{
    public const string SiteUrl = "https://cozinema.test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Database", connectionString);
        builder.UseSetting("Site:Url", SiteUrl);
    }
}
