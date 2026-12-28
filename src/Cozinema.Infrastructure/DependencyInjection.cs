using Cozinema.Application.Accounts;
using Cozinema.Application.Catalog;
using Cozinema.Application.CatalogAdmin.Dishes;
using Cozinema.Application.CatalogAdmin.Ingredients;
using Cozinema.Application.CatalogAdmin.Recipes;
using Cozinema.Application.CatalogAdmin.Titles;
using Cozinema.Application.Search;
using Cozinema.Infrastructure.Accounts;
using Cozinema.Infrastructure.Catalog;
using Cozinema.Infrastructure.CatalogAdmin;
using Cozinema.Infrastructure.Database;
using Cozinema.Infrastructure.Search;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Cozinema.Infrastructure;

public static class DependencyInjection
{
    public const string ReadyTag = "ready";

    // For a server that stops answering, which cannot enforce its own limit. The limit of a command is
    // longer than the one of the server, which gives a clearer error.
    private const int ConnectionTimeoutSeconds = 5;
    private const int CommandTimeoutSeconds = 8;

    private static readonly TimeSpan DatabaseCheckTimeout = TimeSpan.FromSeconds(3);

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(configuration.GetRequiredConnectionString("Database"))
        {
            Timeout = ConnectionTimeoutSeconds,
            CommandTimeout = CommandTimeoutSeconds,
        }.ConnectionString;

        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddDbContext<CozinemaDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));

        // In the database, so a new container keeps the sessions open. The name must never change.
        services.AddDataProtection().SetApplicationName("cozinema").PersistKeysToDbContext<CozinemaDbContext>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAccountReader, AccountReader>();
        services.AddScoped<ICatalogReader, CatalogReader>();
        services.AddScoped<ISearchReader, SearchReader>();
        services.AddScoped<ITitleRepository, TitleRepository>();
        services.AddScoped<ITitleAdminReader, TitleAdminReader>();
        services.AddScoped<IIngredientRepository, IngredientRepository>();
        services.AddScoped<IIngredientAdminReader, IngredientAdminReader>();
        services.AddScoped<IDishRepository, DishRepository>();
        services.AddScoped<IDishAdminReader, DishAdminReader>();
        services.AddScoped<IRecipeRepository, RecipeRepository>();
        services.AddScoped<IRecipeAdminReader, RecipeAdminReader>();
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: [ReadyTag], timeout: DatabaseCheckTimeout);

        return services;
    }
}
