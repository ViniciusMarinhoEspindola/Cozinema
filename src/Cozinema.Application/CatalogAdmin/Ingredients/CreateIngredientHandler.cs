using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

public sealed class CreateIngredientHandler(IIngredientRepository ingredients, SavedIngredient saved)
{
    public async Task<Result<AdminIngredient>> HandleAsync(
        IngredientInput input, CancellationToken cancellationToken)
    {
        var ingredient = Ingredient.Create(input.Name, input.Allergens, input.AllergensReviewed);
        if (!ingredient.IsSuccess)
        {
            return ingredient.Error.ToAnswer();
        }

        ingredients.Add(ingredient.Value);
        return await saved.SaveAsync(ingredient.Value.Id, cancellationToken);
    }
}
