using Cozinema.Application.Common;

namespace Cozinema.Application.Search;

/// <summary>Finds visible dishes. See <see cref="Catalog.ICatalogReader"/> for what is visible.</summary>
public interface ISearchReader
{
    /// <param name="criteria">What one scene must match.</param>
    /// <param name="approximate">
    /// Whether words with <see cref="SearchText.MinApproximateLength"/> letters or more also match similar ones.
    /// </param>
    /// <param name="page">Part of the results to return.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    Task<PagedList<FoundDish>> SearchAsync(
        SearchCriteria criteria, bool approximate, PageRequest page, CancellationToken cancellationToken);
}
