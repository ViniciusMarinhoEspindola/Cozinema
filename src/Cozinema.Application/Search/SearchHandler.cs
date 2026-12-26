using Cozinema.Application.Common;
using Cozinema.Domain;
using FluentValidation;

namespace Cozinema.Application.Search;

public sealed class SearchHandler(ISearchReader reader, IValidator<SearchRequest> validator)
{
    public async Task<Result<PagedList<FoundDish>>> HandleAsync(
        SearchRequest request, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            return InvalidRequest.From(validation);
        }

        var criteria = new SearchCriteria(
            SearchText.Parse(request.Text), request.Type, request.Anime, request.Category);
        return await reader.SearchAsync(criteria, request, cancellationToken);
    }
}
