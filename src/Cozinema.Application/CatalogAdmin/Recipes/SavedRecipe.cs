using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Recipes;

/// <summary>Saves and answers with the recipe as it is now, with the versions for the next edit.</summary>
public sealed class SavedRecipe(IRecipeRepository recipes, IRecipeAdminReader reader)
{
    public async Task<Result<AdminRecipe>> SaveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await recipes.SaveAsync(cancellationToken) is { } failure)
        {
            return failure;
        }

        return await reader.FindAsync(id, cancellationToken) is { } recipe ? recipe : Errors.NotFound;
    }
}
