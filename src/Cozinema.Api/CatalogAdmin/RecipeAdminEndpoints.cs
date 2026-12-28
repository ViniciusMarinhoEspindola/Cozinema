using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Recipes;
using Cozinema.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.CatalogAdmin;

internal static class RecipeAdminEndpoints
{
    public static void AddRecipeAdmin(this IServiceCollection services)
    {
        services.AddScoped<SavedRecipe>();
        services.AddScoped<ListRecipesHandler>();
        services.AddScoped<GetAdminRecipeHandler>();
        services.AddScoped<CreateRecipeHandler>();
        services.AddScoped<OpenDraftHandler>();
        services.AddScoped<SaveDraftHandler>();
        services.AddScoped<DiscardDraftHandler>();
        services.AddScoped<PublishRecipeHandler>();
        services.AddScoped<ArchiveRecipeHandler>();
    }

    public static void MapRecipeAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet("/recipes", ListAsync).DescribeRead("ListRecipes", StatusCodes.Status400BadRequest);
        admin.MapPost("/recipes", CreateAsync).DescribeWrite("CreateRecipe");
        admin.MapGet("/recipes/{id:guid}", GetAsync).DescribeRead("GetAdminRecipe", StatusCodes.Status404NotFound);
        admin.MapPost("/recipes/{id:guid}/draft", OpenDraftAsync)
            .DescribeWrite("OpenDraft", StatusCodes.Status404NotFound);
        admin.MapPut("/recipes/{id:guid}/draft", SaveDraftAsync)
            .DescribeWrite("SaveDraft", StatusCodes.Status404NotFound);
        admin.MapDelete("/recipes/{id:guid}/draft", DiscardDraftAsync)
            .DescribeWrite("DiscardDraft", StatusCodes.Status404NotFound);
        admin.MapPost("/recipes/{id:guid}/publish", PublishAsync)
            .DescribeWrite("PublishRecipe", StatusCodes.Status404NotFound);
        admin.MapPost("/recipes/{id:guid}/archive", ArchiveAsync)
            .DescribeWrite("ArchiveRecipe", StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<PagedList<AdminRecipeItem>>, ProblemHttpResult>> ListAsync(
        ListRecipesHandler handler,
        CancellationToken cancellationToken,
        string? q = null,
        bool? hasDraft = null,
        int page = 1,
        int pageSize = PageRequest.DefaultSize) =>
        (await handler.HandleAsync(new ListRequest(q, page, pageSize), hasDraft, cancellationToken)).ToOk();

    private static async Task<Results<Ok<AdminRecipe>, ProblemHttpResult>> GetAsync(
        Guid id, GetAdminRecipeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToOk();

    private static async Task<Results<Created<AdminRecipe>, ProblemHttpResult>> CreateAsync(
        NewRecipeInput input, CreateRecipeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(input, cancellationToken)).ToCreated(recipe => $"/api/v1/admin/recipes/{recipe.Id}");

    private static async Task<Results<Ok<AdminRecipe>, ProblemHttpResult>> OpenDraftAsync(
        Guid id, OpenDraftHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToOk();

    private static async Task<Results<Ok<AdminRecipe>, ProblemHttpResult>> SaveDraftAsync(
        Guid id, uint version, RecipeInput input, SaveDraftHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, input, cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DiscardDraftAsync(
        Guid id, uint version, DiscardDraftHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToNoContent();

    private static async Task<Results<Ok<AdminRecipe>, ProblemHttpResult>> PublishAsync(
        Guid id, uint version, PublishRecipeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToOk();

    private static async Task<Results<Ok<AdminRecipe>, ProblemHttpResult>> ArchiveAsync(
        Guid id, uint version, ArchiveRecipeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToOk();
}
