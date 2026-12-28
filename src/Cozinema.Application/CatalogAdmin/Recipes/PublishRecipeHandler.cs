using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class PublishRecipeHandler(IRecipeRepository recipes, SavedRecipe saved)
{
    /// <summary>The version proves that what goes live is what the person saw in the preview.</summary>
    public async Task<Result<AdminRecipe>> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var found = await recipes.FindDraftAsync(id, version, cancellationToken);
        if (!found.IsSuccess)
        {
            return found.Error;
        }

        var published = Publish(found.Value);
        return published.IsSuccess ? await saved.SaveAsync(id, cancellationToken) : published.Error.ToAnswer();
    }

    private Result<RecipeStatus> Publish(RecipeInEdit found)
    {
        if (found.Revision is { } revision)
        {
            recipes.Remove(revision);
            return found.Recipe.PublishRevision(revision);
        }

        var submitted = found.Recipe.Submit();
        return submitted.IsSuccess ? found.Recipe.Publish() : submitted;
    }
}
