using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class DeleteTitleHandler(ITitleRepository titles)
{
    /// <summary>Null when it was deleted.</summary>
    public async Task<DomainError?> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var title = await titles.FindAsync(id, version, cancellationToken);
        if (!title.IsSuccess)
        {
            return title.Error;
        }

        if (title.Value.Episodes.Count > 0)
        {
            return Errors.InUse;
        }

        // The database refuses it if there is a scene.
        titles.Remove(title.Value);
        return await titles.SaveAsync(cancellationToken);
    }
}
