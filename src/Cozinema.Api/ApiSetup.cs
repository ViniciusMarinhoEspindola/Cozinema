using System.Text.Json.Serialization;
using Cozinema.Api.Catalog;
using Cozinema.Api.Health;
using Cozinema.Api.Http;
using Cozinema.Api.Search;
using Cozinema.Infrastructure;

namespace Cozinema.Api;

/// <summary>Services and pipeline of the API, apart from Program so the tests can use them too.</summary>
internal static class ApiSetup
{
    public static void AddApi(this WebApplicationBuilder builder)
    {
        builder.Services.AddProblems();
        builder.Services.AddLoginByDefault();
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddCatalog();
        builder.Services.AddSearch();
    }

    public static void UseApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseMiddleware<PublicCacheMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealthEndpoints();
        var api = app.MapGroup("/api/v1");
        api.MapCatalogEndpoints();
        api.MapSearchEndpoints();

        // Without this, the login rule would answer 401 to addresses that do not exist.
        app.MapFallback("{*path}", () => TypedResults.NotFound()).AllowAnonymous();
    }
}
