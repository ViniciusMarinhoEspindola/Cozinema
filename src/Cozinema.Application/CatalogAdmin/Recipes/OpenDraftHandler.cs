using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class OpenDraftHandler(IRecipeRepository recipes, SavedRecipe saved, TimeProvider clock)
{
    /// <summary>Starts to edit a recipe that is on the site, or goes on with the draft that it already has.</summary>
    public async Task<Result<AdminRecipe>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await recipes.FindAsync(id, cancellationToken) is not { } found)
        {
            return Errors.NotFound;
        }

        if (found.Draft is null)
        {
            var revision = found.Recipe.StartRevision(clock.GetUtcNow());
            if (!revision.IsSuccess)
            {
                return revision.Error.ToAnswer();
            }

            recipes.Add(revision.Value);
        }

        return await saved.SaveAsync(id, cancellationToken);
    }
}
