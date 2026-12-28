using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

public sealed class GetIngredientHandler(IIngredientAdminReader reader)
{
    public async Task<Result<AdminIngredient>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        await reader.FindAsync(id, cancellationToken) is { } ingredient ? ingredient : Errors.NotFound;
}
