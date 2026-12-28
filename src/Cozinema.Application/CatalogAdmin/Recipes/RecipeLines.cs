using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Recipes;

/// <summary>Ingredients and steps that were received, already checked. An error says which line it is in.</summary>
internal sealed record RecipeLines(IReadOnlyList<IngredientLine> Ingredients, IReadOnlyList<StepLine> Steps)
{
    public static async Task<Result<RecipeLines>> CheckAsync(
        IRecipeRepository recipes, RecipeInput input, CancellationToken cancellationToken)
    {
        // The JSON reader lets a null through inside a list.
        var known = await recipes.FindIngredientsAsync(
            [.. input.Ingredients.Where(line => line is not null).Select(line => line.IngredientId).Distinct()],
            cancellationToken);

        var ingredients = new List<IngredientLine>();
        foreach (var (index, line) in input.Ingredients.Index())
        {
            var path = $"ingredients[{index}]";
            if (line is null)
            {
                return Rules.Invalid(path, "The line is empty.");
            }

            if (!known.TryGetValue(line.IngredientId, out var ingredient))
            {
                return Rules.Invalid($"{path}.ingredientId", "The ingredient does not exist.");
            }

            var added = IngredientLine.Create(ingredient, line.Quantity, line.Unit, line.Note, line.Substitute);
            if (!added.IsSuccess)
            {
                return added.Error.ToAnswer(path);
            }

            ingredients.Add(added.Value);
        }

        var steps = new List<StepLine>();
        foreach (var (index, line) in input.Steps.Index())
        {
            var path = $"steps[{index}]";
            if (line is null)
            {
                return Rules.Invalid(path, "The line is empty.");
            }

            var added = StepLine.Create(line.Text, line.TimerSeconds);
            if (!added.IsSuccess)
            {
                return added.Error.ToAnswer(path);
            }

            steps.Add(added.Value);
        }

        return new RecipeLines(ingredients, steps);
    }
}
