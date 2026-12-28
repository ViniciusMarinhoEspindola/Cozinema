using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

/// <summary>Saves and answers with the title as it is now, with the versions for the next edit.</summary>
public sealed class SavedTitle(ITitleRepository titles, ITitleAdminReader reader)
{
    public async Task<Result<AdminTitle>> SaveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await titles.SaveAsync(cancellationToken) is { } failure)
        {
            return failure;
        }

        return await reader.FindAsync(id, cancellationToken) is { } title ? title : Errors.NotFound;
    }
}
