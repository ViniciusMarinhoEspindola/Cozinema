using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class SaveDraftHandler(IRecipeRepository recipes, SavedRecipe saved, TimeProvider clock)
{
    /// <summary>The site keeps showing what was published.</summary>
    public async Task<Result<AdminRecipe>> HandleAsync(
        Guid id, uint version, RecipeInput input, CancellationToken cancellationToken)
    {
        var found = await recipes.FindDraftAsync(id, version, cancellationToken);
        if (!found.IsSuccess)
        {
            return found.Error;
        }

        var lines = await RecipeLines.CheckAsync(recipes, input, cancellationToken);
        if (!lines.IsSuccess)
        {
            return lines.Error;
        }

        var changed = found.Value.Draft!.Change(
            input.Name,
            input.Servings,
            input.Minutes,
            input.Difficulty,
            input.ContainsAlcohol,
            input.Description,
            lines.Value.Ingredients,
            lines.Value.Steps,
            clock.GetUtcNow());
        return changed.IsSuccess ? await saved.SaveAsync(id, cancellationToken) : changed.Error.ToAnswer();
    }
}
