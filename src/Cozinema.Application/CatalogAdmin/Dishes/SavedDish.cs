using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

/// <summary>Saves and answers with the dish as it is now, with the versions for the next edit.</summary>
public sealed class SavedDish(IDishRepository dishes, IDishAdminReader reader)
{
    public async Task<Result<AdminDish>> SaveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await dishes.SaveAsync(cancellationToken) is { } failure)
        {
            return failure;
        }

        return await reader.FindAsync(id, cancellationToken) is { } dish ? dish : Errors.NotFound;
    }
}
