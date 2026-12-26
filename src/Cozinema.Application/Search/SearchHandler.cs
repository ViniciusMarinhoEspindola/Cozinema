using Cozinema.Application.Common;
using Cozinema.Domain;
using FluentValidation;

namespace Cozinema.Application.Search;

public sealed class SearchHandler(ISearchReader reader, IValidator<SearchRequest> validator)
{
    public async Task<Result<SearchResults>> HandleAsync(
        SearchRequest request, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return InvalidRequest.From(validation);
        }

        var criteria = new SearchCriteria(
            SearchText.Parse(request.Text), request.Type, request.Anime, request.Category);
        var found = await reader.SearchAsync(criteria, approximate: false, request, cancellationToken);
        var approximate = false;

        // Only when nothing was found, so forgiving typos never makes a good search worse.
        if (found.Total == 0 && criteria.Text.Words.Any(word => word.Length >= SearchText.MinApproximateLength))
        {
            found = await reader.SearchAsync(criteria, approximate: true, request, cancellationToken);
            approximate = found.Total > 0;
        }

        return new SearchResults(found.Items, found.Page, found.PageSize, found.Total, approximate);
    }
}
