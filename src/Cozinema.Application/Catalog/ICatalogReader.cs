using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.Catalog;

/// <summary>
/// Reads what is public. A dish is visible when it has a published recipe and a scene, and nothing
/// that belongs to a dish that is not visible is returned.
/// </summary>
public interface ICatalogReader
{
    Task<TitleDetails?> FindTitleAsync(Slug slug, PageRequest page, CancellationToken cancellationToken);

    Task<DishDetails?> FindDishAsync(Slug slug, CancellationToken cancellationToken);

    Task<PublishedRecipe?> FindRecipeAsync(Guid id, CancellationToken cancellationToken);
}
