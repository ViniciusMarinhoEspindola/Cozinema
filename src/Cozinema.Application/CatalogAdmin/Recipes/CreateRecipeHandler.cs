using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class CreateRecipeHandler(IRecipeRepository recipes, SavedRecipe saved, TimeProvider clock)
{
    /// <summary>The recipe starts as a draft, out of the site.</summary>
    public async Task<Result<AdminRecipe>> HandleAsync(NewRecipeInput input, CancellationToken cancellationToken)
    {
        if (await recipes.FindDishAsync(input.DishId, cancellationToken) is not { } dish)
        {
            return Rules.Invalid("dishId", "The dish does not exist.");
        }

        var lines = await RecipeLines.CheckAsync(recipes, input, cancellationToken);
        if (!lines.IsSuccess)
        {
            return lines.Error;
        }

        var recipe = Recipe.Create(
            dish,
            input.Name,
            input.Servings,
            input.Minutes,
            input.Difficulty,
            input.ContainsAlcohol,
            clock.GetUtcNow(),
            input.Description,
            lines.Value.Ingredients,
            lines.Value.Steps);
        if (!recipe.IsSuccess)
        {
            return recipe.Error.ToAnswer();
        }

        recipes.Add(recipe.Value);
        return await saved.SaveAsync(recipe.Value.Id, cancellationToken);
    }
}
