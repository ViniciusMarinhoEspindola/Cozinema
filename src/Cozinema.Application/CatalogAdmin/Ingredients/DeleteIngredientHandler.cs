using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

public sealed class DeleteIngredientHandler(IIngredientRepository ingredients)
{
    /// <summary>Null when it was deleted.</summary>
    public async Task<DomainError?> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var ingredient = await ingredients.FindAsync(id, version, cancellationToken);
        if (!ingredient.IsSuccess)
        {
            return ingredient.Error;
        }

        // The database refuses it if there is a recipe, even one that nobody sees.
        ingredients.Remove(ingredient.Value);
        return await ingredients.SaveAsync(cancellationToken);
    }
}
