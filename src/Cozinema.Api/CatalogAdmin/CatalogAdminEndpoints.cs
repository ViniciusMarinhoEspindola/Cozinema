using Cozinema.Api.Accounts;
using Cozinema.Application.Accounts;
using Cozinema.Application.CatalogAdmin;
using FluentValidation;

namespace Cozinema.Api.CatalogAdmin;

/// <summary>Everything that maintains the catalog, behind a single permission. See docs/specs/catalog-admin.md.</summary>
internal static class CatalogAdminEndpoints
{
    public static void AddCatalogAdmin(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<ListRequest>, ListRequestValidator>();
        services.AddTitleAdmin();
        services.AddIngredientAdmin();
        services.AddDishAdmin();
        services.AddRecipeAdmin();
    }

    public static void MapCatalogAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/admin").RequireCapability(Capability.ManageCatalog);
        admin.MapTitleAdminEndpoints();
        admin.MapIngredientAdminEndpoints();
        admin.MapDishAdminEndpoints();
        admin.MapRecipeAdminEndpoints();
    }
}
