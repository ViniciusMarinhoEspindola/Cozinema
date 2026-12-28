using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Recipes;

/// <summary>Recipes to be changed. Whoever finds one keeps other edits of the same dish waiting.</summary>
public interface IRecipeRepository
{
    /// <summary>The recipe by its own id. The id of a revision finds nothing.</summary>
    Task<RecipeInEdit?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The recipe, if it still has this version.</summary>
    Task<Result<RecipeInEdit>> FindAsync(Guid id, uint version, CancellationToken cancellationToken);

    /// <summary>The recipe, if its draft still has this version.</summary>
    Task<Result<RecipeInEdit>> FindDraftAsync(Guid id, uint version, CancellationToken cancellationToken);

    /// <summary>A dish, only to receive a recipe.</summary>
    Task<Dish?> FindDishAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The ingredients that exist, by id, only to be used in a recipe.</summary>
    Task<IReadOnlyDictionary<Guid, Ingredient>> FindIngredientsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    void Add(Recipe recipe);

    void Remove(Recipe recipe);

    /// <summary>Null when everything was saved. Otherwise nothing was.</summary>
    Task<DomainError?> SaveAsync(CancellationToken cancellationToken);
}

/// <param name="Recipe">What has the address on the site.</param>
/// <param name="Revision">Changes to a recipe that is on the site.</param>
public sealed record RecipeInEdit(Recipe Recipe, Recipe? Revision)
{
    /// <summary>What can be edited. A recipe that was never published is its own draft.</summary>
    public Recipe? Draft => Recipe.Status == RecipeStatus.Draft ? Recipe : Revision;
}
