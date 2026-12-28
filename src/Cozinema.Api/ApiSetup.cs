using System.Text.Json.Serialization;
using Cozinema.Api.Accounts;
using Cozinema.Api.Catalog;
using Cozinema.Api.CatalogAdmin;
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
        builder.Services.AddSingleton(SiteAddress.From(builder.Configuration));
        builder.Services.AddProblems();
        builder.AddWriteLimits();
        builder.Services.AddLoginByDefault(builder.Configuration, builder.Environment);
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

            // By default "5" is also read as a number, and the contract would say number or text.
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;

            // A field that is missing is an error of who sends it, not an empty value to be saved.
            options.SerializerOptions.RespectNullableAnnotations = true;
            options.SerializerOptions.RespectRequiredConstructorParameters = true;
        });
        builder.Services.AddApiDescription();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddAccounts(builder.Configuration);
        builder.Services.AddCatalog();
        builder.Services.AddSearch();
        builder.Services.AddCatalogAdmin();
    }

    public static void UseApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseMiddleware<PublicCacheMiddleware>();
        app.UseMiddleware<SameOriginWritesMiddleware>();
        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();

        app.MapHealthEndpoints();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        var api = app.MapGroup("/api/v1");
        api.MapAuthEndpoints();
        api.MapAccountEndpoints();
        api.MapCatalogEndpoints();
        api.MapSearchEndpoints();
        api.MapCatalogAdminEndpoints();

        // Without this, the login rule would answer 401 to addresses that do not exist.
        app.MapFallback("{*path}", () => TypedResults.NotFound()).AllowAnonymous().ExcludeFromDescription();
    }
}
