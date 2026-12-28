using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

public interface IAccountReader
{
    /// <summary>Null when the account does not exist anymore.</summary>
    Task<Role?> FindRoleAsync(Guid userId, CancellationToken cancellationToken);

    Task<AccountDetails?> FindAccountAsync(Guid userId, CancellationToken cancellationToken);
}
