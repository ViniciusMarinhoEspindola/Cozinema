using Cozinema.Api.Http;
using Cozinema.Application.Common;
using Cozinema.Application.Search;
using Cozinema.Domain.Catalog;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Cozinema.Api.Search;

internal static class SearchEndpoints
{
    public static void AddSearch(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<SearchRequest>, SearchRequestValidator>();
        services.AddScoped<SearchHandler>();
    }

    public static void MapSearchEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/search", SearchAsync)
            .AllowAnonymous()
            .WithMetadata(new PublicCacheMetadata())
            .WithName("Search")
            .WithTags("Search")
            .ProducesProblems(StatusCodes.Status400BadRequest);

    private static async Task<Results<Ok<SearchResults>, ProblemHttpResult>> SearchAsync(
        SearchHandler handler,
        CancellationToken cancellationToken,
        [FromQuery(Name = "q")] string? text = null,
        TitleType? type = null,
        bool? anime = null,
        DishCategory? category = null,
        int page = 1,
        int pageSize = PageRequest.DefaultSize)
    {
        var request = new SearchRequest(text, type, anime, category, page, pageSize);
        var result = await handler.HandleAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
