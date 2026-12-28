using Cozinema.Application.Common;

namespace Cozinema.Application.CatalogAdmin.Recipes;

/// <summary>Everything, including what is not on the site.</summary>
public interface IRecipeAdminReader
{
    /// <param name="request">Page and text, which is part of the name of the recipe or of the dish.</param>
    /// <param name="hasDraft">
    /// Only the recipes with changes that are not on the site, the forgotten ones first, or only the others.
    /// Null for all.
    /// </param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<PagedList<AdminRecipeItem>> ListAsync(
        ListRequest request, bool? hasDraft, CancellationToken cancellationToken);

    Task<AdminRecipe?> FindAsync(Guid id, CancellationToken cancellationToken);
}
