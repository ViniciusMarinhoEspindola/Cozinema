using Cozinema.Application.Common;

namespace Cozinema.Application.CatalogAdmin.Titles;

/// <summary>Everything, including what is not on the site.</summary>
public interface ITitleAdminReader
{
    Task<PagedList<AdminTitleItem>> ListAsync(ListRequest request, CancellationToken cancellationToken);

    Task<AdminTitle?> FindAsync(Guid id, CancellationToken cancellationToken);
}
