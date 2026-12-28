using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Ingredients;
using Cozinema.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.CatalogAdmin;

internal static class IngredientAdminEndpoints
{
    public static void AddIngredientAdmin(this IServiceCollection services)
    {
        services.AddScoped<SavedIngredient>();
        services.AddScoped<ListIngredientsHandler>();
        services.AddScoped<GetIngredientHandler>();
        services.AddScoped<CreateIngredientHandler>();
        services.AddScoped<UpdateIngredientHandler>();
        services.AddScoped<DeleteIngredientHandler>();
    }

    public static void MapIngredientAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet("/ingredients", ListAsync).DescribeRead("ListIngredients", StatusCodes.Status400BadRequest);
        admin.MapPost("/ingredients", CreateAsync).DescribeWrite("CreateIngredient");
        admin.MapGet("/ingredients/{id:guid}", GetAsync)
            .DescribeRead("GetIngredient", StatusCodes.Status404NotFound);
        admin.MapPut("/ingredients/{id:guid}", UpdateAsync)
            .DescribeWrite("UpdateIngredient", StatusCodes.Status404NotFound);
        admin.MapDelete("/ingredients/{id:guid}", DeleteAsync)
            .DescribeWrite("DeleteIngredient", StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<PagedList<AdminIngredient>>, ProblemHttpResult>> ListAsync(
        ListIngredientsHandler handler,
        CancellationToken cancellationToken,
        string? q = null,
        int page = 1,
        int pageSize = PageRequest.DefaultSize) =>
        (await handler.HandleAsync(new ListRequest(q, page, pageSize), cancellationToken)).ToOk();

    private static async Task<Results<Ok<AdminIngredient>, ProblemHttpResult>> GetAsync(
        Guid id, GetIngredientHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToOk();

    private static async Task<Results<Created<AdminIngredient>, ProblemHttpResult>> CreateAsync(
        IngredientInput input, CreateIngredientHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(input, cancellationToken))
        .ToCreated(ingredient => $"/api/v1/admin/ingredients/{ingredient.Id}");

    private static async Task<Results<Ok<AdminIngredient>, ProblemHttpResult>> UpdateAsync(
        Guid id,
        uint version,
        IngredientInput input,
        UpdateIngredientHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, input, cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, uint version, DeleteIngredientHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToNoContent();
}
