using Cozinema.Application.Common;

namespace Cozinema.Application.CatalogAdmin.Dishes;

/// <summary>Everything, including what is not on the site.</summary>
public interface IDishAdminReader
{
    Task<PagedList<AdminDishItem>> ListAsync(ListRequest request, CancellationToken cancellationToken);

    Task<AdminDish?> FindAsync(Guid id, CancellationToken cancellationToken);
}
