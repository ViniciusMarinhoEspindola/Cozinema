using Cozinema.Application.Common;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

public interface IIngredientAdminReader
{
    Task<PagedList<AdminIngredient>> ListAsync(ListRequest request, CancellationToken cancellationToken);

    Task<AdminIngredient?> FindAsync(Guid id, CancellationToken cancellationToken);
}
