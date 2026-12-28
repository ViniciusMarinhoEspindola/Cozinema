using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class ArchiveRecipeHandler(IRecipeRepository recipes, SavedRecipe saved)
{
    /// <summary>Takes the recipe out of the site for good.</summary>
    public async Task<Result<AdminRecipe>> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var found = await recipes.FindAsync(id, version, cancellationToken);
        if (!found.IsSuccess)
        {
            return found.Error;
        }

        var archived = found.Value.Recipe.Archive(hasRevision: found.Value.Revision is not null);
        return archived.IsSuccess ? await saved.SaveAsync(id, cancellationToken) : archived.Error.ToAnswer();
    }
}
