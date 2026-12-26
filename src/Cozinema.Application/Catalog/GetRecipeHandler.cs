using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;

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

        var allergens = AllergenSummary.From([.. recipe.Ingredients.Select(ingredient => ingredient.Allergens)]);

        return new RecipeDetails(
            recipe.Id,
            recipe.Name,
            recipe.Description,
            recipe.Dish,
            recipe.Servings,
            recipe.Minutes,
            recipe.Difficulty,
            recipe.ContainsAlcohol,
            new RecipeAllergens(allergens.ReviewStatus, allergens.Contains, SubstitutesCovered: false),
            [.. recipe.Ingredients.Select(ingredient => ingredient.Details)],
            recipe.Steps);
    }
}
