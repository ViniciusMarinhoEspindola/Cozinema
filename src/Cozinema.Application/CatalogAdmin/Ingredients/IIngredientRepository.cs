using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

/// <summary>Ingredients, to be changed.</summary>
public interface IIngredientRepository
{
    /// <summary>The ingredient, if it still has this version.</summary>
    Task<Result<Ingredient>> FindAsync(Guid id, uint version, CancellationToken cancellationToken);

    void Add(Ingredient ingredient);

    void Remove(Ingredient ingredient);

    /// <summary>Null when everything was saved. Otherwise nothing was.</summary>
    Task<DomainError?> SaveAsync(CancellationToken cancellationToken);
}
