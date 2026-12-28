using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.Accounts;

public sealed class ExportAccountHandler(IAccountReader reader)
{
    public async Task<Result<AccountExport>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        await reader.ExportAsync(userId, cancellationToken) is { } export ? export : Errors.NotFound;
}
