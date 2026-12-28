using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.Catalog;

public sealed class GetRecipeHandler(ICatalogReader reader)
{
    public async Task<Result<RecipeDetails>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var recipe = await reader.FindRecipeAsync(id, cancellationToken);
        if (recipe is null)
        {
            return Errors.NotFound;
        }

        return new RecipeDetails(
            recipe.Id,
            recipe.Name,
            recipe.Description,
            recipe.Dish,
            recipe.Servings,
            recipe.Minutes,
            recipe.Difficulty,
            recipe.ContainsAlcohol,
            RecipeAllergens.From(recipe.Ingredients.Select(ingredient => ingredient.Allergens)),
            [.. recipe.Ingredients.Select(ingredient => ingredient.Details)],
            recipe.Steps);
    }
}
