using Cozinema.Application.Common;

namespace Cozinema.Application.Search;

/// <summary>Finds visible dishes. See <see cref="Catalog.ICatalogReader"/> for what is visible.</summary>
public interface ISearchReader
{
    Task<PagedList<FoundDish>> SearchAsync(
        SearchCriteria criteria, PageRequest page, CancellationToken cancellationToken);
}
