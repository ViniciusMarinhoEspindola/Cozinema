using Cozinema.Api.Http;
using Cozinema.Application.Catalog;
using Cozinema.Application.Common;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.Catalog;

internal static class CatalogEndpoints
{
    public static void AddCatalog(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<PageRequest>, PageRequestValidator>();
        services.AddScoped<GetTitleHandler>();
        services.AddScoped<GetDishHandler>();
        services.AddScoped<GetRecipeHandler>();
    }

    public static void MapCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/titles/{slug}", GetTitleAsync).AllowAnonymous().WithMetadata(new PublicCacheMetadata());
        endpoints.MapGet("/dishes/{slug}", GetDishAsync).AllowAnonymous().WithMetadata(new PublicCacheMetadata());
        endpoints.MapGet("/recipes/{id:guid}", GetRecipeAsync)
            .AllowAnonymous().WithMetadata(new PublicCacheMetadata());
    }

    private static async Task<Results<Ok<TitleDetails>, ProblemHttpResult>> GetTitleAsync(
        string slug,
        GetTitleHandler handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PageRequest.DefaultSize)
    {
        var result = await handler.HandleAsync(slug, new PageRequest(page, pageSize), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<DishDetails>, ProblemHttpResult>> GetDishAsync(
        string slug, GetDishHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(slug, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<RecipeDetails>, ProblemHttpResult>> GetRecipeAsync(
        Guid id, GetRecipeHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(id, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
