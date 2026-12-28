using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

/// <summary>Saves and answers with the ingredient as it is now, with the version for the next edit.</summary>
public sealed class SavedIngredient(IIngredientRepository ingredients, IIngredientAdminReader reader)
{
    public async Task<Result<AdminIngredient>> SaveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await ingredients.SaveAsync(cancellationToken) is { } failure)
        {
            return failure;
        }

        return await reader.FindAsync(id, cancellationToken) is { } ingredient ? ingredient : Errors.NotFound;
    }
}
