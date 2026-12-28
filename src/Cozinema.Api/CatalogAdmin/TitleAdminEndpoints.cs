using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Titles;
using Cozinema.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Cozinema.Api.CatalogAdmin;

internal static class TitleAdminEndpoints
{
    public static void AddTitleAdmin(this IServiceCollection services)
    {
        services.AddScoped<SavedTitle>();
        services.AddScoped<ListTitlesHandler>();
        services.AddScoped<GetAdminTitleHandler>();
        services.AddScoped<CreateTitleHandler>();
        services.AddScoped<UpdateTitleHandler>();
        services.AddScoped<DeleteTitleHandler>();
        services.AddScoped<AddEpisodeHandler>();
        services.AddScoped<UpdateEpisodeHandler>();
        services.AddScoped<DeleteEpisodeHandler>();
    }

    public static void MapTitleAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet("/titles", ListAsync).DescribeRead("ListTitles", StatusCodes.Status400BadRequest);
        admin.MapPost("/titles", CreateAsync).DescribeWrite("CreateTitle");
        admin.MapGet("/titles/{id:guid}", GetAsync).DescribeRead("GetAdminTitle", StatusCodes.Status404NotFound);
        admin.MapPut("/titles/{id:guid}", UpdateAsync).DescribeWrite("UpdateTitle", StatusCodes.Status404NotFound);
        admin.MapDelete("/titles/{id:guid}", DeleteAsync).DescribeWrite("DeleteTitle", StatusCodes.Status404NotFound);
        admin.MapPost("/titles/{id:guid}/episodes", AddEpisodeAsync)
            .DescribeWrite("AddEpisode", StatusCodes.Status404NotFound);
        admin.MapPut("/episodes/{id:guid}", UpdateEpisodeAsync)
            .DescribeWrite("UpdateEpisode", StatusCodes.Status404NotFound);
        admin.MapDelete("/episodes/{id:guid}", DeleteEpisodeAsync)
            .DescribeWrite("DeleteEpisode", StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<PagedList<AdminTitleItem>>, ProblemHttpResult>> ListAsync(
        ListTitlesHandler handler,
        CancellationToken cancellationToken,
        string? q = null,
        int page = 1,
        int pageSize = PageRequest.DefaultSize) =>
        (await handler.HandleAsync(new ListRequest(q, page, pageSize), cancellationToken)).ToOk();

    private static async Task<Results<Ok<AdminTitle>, ProblemHttpResult>> GetAsync(
        Guid id, GetAdminTitleHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToOk();

    private static async Task<Results<Created<AdminTitle>, ProblemHttpResult>> CreateAsync(
        TitleInput input, CreateTitleHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(input, cancellationToken))
        .ToCreated(title => $"/api/v1/admin/titles/{title.Id}");

    private static async Task<Results<Ok<AdminTitle>, ProblemHttpResult>> UpdateAsync(
        Guid id, uint version, TitleInput input, UpdateTitleHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, input, cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, uint version, DeleteTitleHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToNoContent();

    private static async Task<Results<Created<AdminTitle>, ProblemHttpResult>> AddEpisodeAsync(
        Guid id, EpisodeInput input, AddEpisodeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, input, cancellationToken)).ToCreated();

    private static async Task<Results<Ok<AdminTitle>, ProblemHttpResult>> UpdateEpisodeAsync(
        Guid id, uint version, EpisodeInput input, UpdateEpisodeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, input, cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteEpisodeAsync(
        Guid id, uint version, DeleteEpisodeHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, version, cancellationToken)).ToNoContent();
}
