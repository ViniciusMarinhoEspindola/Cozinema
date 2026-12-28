using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

public sealed class UpdateIngredientHandler(IIngredientRepository ingredients, SavedIngredient saved)
{
    public async Task<Result<AdminIngredient>> HandleAsync(
        Guid id, uint version, IngredientInput input, CancellationToken cancellationToken)
    {
        var ingredient = await ingredients.FindAsync(id, version, cancellationToken);
        if (!ingredient.IsSuccess)
        {
            return ingredient.Error;
        }

        var updated = ingredient.Value.Update(input.Name, input.Allergens, input.AllergensReviewed);
        return updated.IsSuccess ? await saved.SaveAsync(id, cancellationToken) : updated.Error.ToAnswer();
    }
}
