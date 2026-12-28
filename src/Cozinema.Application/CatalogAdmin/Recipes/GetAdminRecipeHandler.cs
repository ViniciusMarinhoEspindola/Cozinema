using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class GetAdminRecipeHandler(IRecipeAdminReader reader)
{
    public async Task<Result<AdminRecipe>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        await reader.FindAsync(id, cancellationToken) is { } recipe ? recipe : Errors.NotFound;
}
