using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class DiscardDraftHandler(IRecipeRepository recipes)
{
    /// <summary>Null when it was discarded. A recipe that was never published stops existing.</summary>
    public async Task<DomainError?> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var found = await recipes.FindDraftAsync(id, version, cancellationToken);
        if (!found.IsSuccess)
        {
            return found.Error;
        }

        recipes.Remove(found.Value.Draft!);
        return await recipes.SaveAsync(cancellationToken);
    }
}
