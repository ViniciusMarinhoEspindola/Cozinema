using Cozinema.Domain;
using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

/// <summary>Only for the console command. No route changes a role.</summary>
public sealed class SetRoleHandler(IUserRepository users)
{
    public async Task<Result<User>> HandleAsync(string email, Role role, CancellationToken cancellationToken)
    {
        var found = await users.FindByEmailAsync(email.Trim(), cancellationToken);
        if (found.Count != 1)
        {
            // An address can pass from one Google account to another. Guessing could promote the wrong person.
            return found.Count == 0
                ? new DomainError("user.not_found", "No account has this email. The person needs to sign in once.")
                : new DomainError("user.ambiguous", "More than one account has this email.");
        }

        found[0].ChangeRole(role);
        await users.SaveAsync(cancellationToken);
        return found[0];
    }
}
