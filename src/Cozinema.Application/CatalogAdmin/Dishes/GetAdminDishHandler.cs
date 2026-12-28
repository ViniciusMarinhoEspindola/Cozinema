using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class GetAdminDishHandler(IDishAdminReader reader)
{
    public async Task<Result<AdminDish>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        await reader.FindAsync(id, cancellationToken) is { } dish ? dish : Errors.NotFound;
}
