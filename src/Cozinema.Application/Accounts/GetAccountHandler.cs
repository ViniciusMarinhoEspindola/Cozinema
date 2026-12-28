using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.Accounts;

public sealed class GetAccountHandler(IAccountReader reader)
{
    public async Task<Result<AccountDetails>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        await reader.FindAccountAsync(userId, cancellationToken) is { } account ? account : Errors.NotFound;
}
