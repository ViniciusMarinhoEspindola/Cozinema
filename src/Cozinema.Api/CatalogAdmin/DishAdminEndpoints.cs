using System.Security.Claims;
using Cozinema.Api.Accounts;
using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Dishes;
using Cozinema.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.CatalogAdmin;

internal static class DishAdminEndpoints
{
    public static void AddDishAdmin(this IServiceCollection services)
    {
        services.AddScoped<SavedDish>();
        services.AddScoped<ListDishesHandler>();
        services.AddScoped<GetAdminDishHandler>();
        services.AddScoped<CreateDishHandler>();
        services.AddScoped<UpdateDishHandler>();
        services.AddScoped<DeleteDishHandler>();
        services.AddScoped<AddAppearanceHandler>();
        services.AddScoped<UpdateAppearanceHandler>();
        services.AddScoped<DeleteAppearanceHandler>();
        services.AddScoped<VerifyTimingHandler>();
    }

    public static void MapDishAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet("/dishes", ListAsync).DescribeRead("ListDishes", StatusCodes.Status400BadRequest);
        admin.MapPost("/dishes", CreateAsync).DescribeWrite("CreateDish");
        admin.MapGet("/dishes/{id:guid}", GetAsync).DescribeRead("GetAdminDish", StatusCodes.Status404NotFound);
        admin.MapPut("/dishes/{id:guid}", UpdateAsync).DescribeWrite("UpdateDish", StatusCodes.Status404NotFound);
        admin.MapDelete("/dishes/{id:guid}", DeleteAsync).DescribeWrite("DeleteDish", StatusCodes.Status404NotFound);
        admin.MapPost("/dishes/{id:guid}/appearances", AddAppearanceAsync)
            .DescribeWrite("AddAppearance", StatusCodes.Status404NotFound);
        admin.MapPut("/appearances/{id:guid}", UpdateAppearanceAsync)
            .DescribeWrite("UpdateAppearance", StatusCodes.Status404NotFound);
        admin.MapDelete("/appearances/{id:guid}", DeleteAppearanceAsync)
            .DescribeWrite("DeleteAppearance", StatusCodes.Status404NotFound);
        admin.MapPost("/appearances/{id:guid}/verify-timing", VerifyTimingAsync)
            .DescribeWrite("VerifyTiming", StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<PagedList<AdminDishItem>>, ProblemHttpResult>> ListAsync(
        ListDishesHandler handler,
        CancellationToken cancellationToken,
        string? q = null,
        int page = 1,
        int pageSize = PageRequest.DefaultSize) =>
        (await handler.HandleAsync(new ListRequest(q, page, pageSize), cancellationToken)).ToOk();

    private static async Task<Results<Ok<AdminDish>, ProblemHttpResult>> GetAsync(
        Guid id, GetAdminDishHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToOk();

    private static async Task<Results<Created<AdminDish>, ProblemHttpResult>> CreateAsync(
        DishInput input, CreateDishHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(input, cancellationToken)).ToCreated(dish => $"/api/v1/admin/dishes/{dish.Id}");

    private static async Task<Results<Ok<AdminDish>, ProblemHttpResult>> UpdateAsync(
        Guid id, uint version, DishInput input, UpdateDishHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, input, cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, uint version, DeleteDishHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToNoContent();

    private static async Task<Results<Created<AdminDish>, ProblemHttpResult>> AddAppearanceAsync(
        Guid id, AppearanceInput input, AddAppearanceHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, input, cancellationToken)).ToCreated();

    private static async Task<Results<Ok<AdminDish>, ProblemHttpResult>> UpdateAppearanceAsync(
        Guid id,
        uint version,
        AppearanceInput input,
        UpdateAppearanceHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, input, cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAppearanceAsync(
        Guid id, uint version, DeleteAppearanceHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToNoContent();

    /// <summary>Who verified comes from the session, and when, from the server.</summary>
    private static async Task<Results<Ok<AdminDish>, ProblemHttpResult>> VerifyTimingAsync(
        Guid id,
        uint version,
        ClaimsPrincipal user,
        VerifyTimingHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, Session.UserIdOf(user), cancellationToken)).ToOk();
}
