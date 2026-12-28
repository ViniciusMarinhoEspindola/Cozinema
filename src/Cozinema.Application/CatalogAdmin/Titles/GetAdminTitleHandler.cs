using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class GetAdminTitleHandler(ITitleAdminReader reader)
{
    public async Task<Result<AdminTitle>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        await reader.FindAsync(id, cancellationToken) is { } title ? title : Errors.NotFound;
}
