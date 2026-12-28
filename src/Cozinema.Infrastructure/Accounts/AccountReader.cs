using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Accounts;

internal sealed class AccountReader(CozinemaDbContext context) : IAccountReader
{
    public Task<Role?> FindRoleAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => (Role?)user.Role)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<AccountDetails?> FindAccountAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new AccountDetails(user.DisplayName, user.Email, user.Role))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<AccountExport?> ExportAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new AccountExport(
                user.Id, user.GoogleSubject, user.Email, user.DisplayName, user.Role, user.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
}
