using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Accounts;

internal sealed class UserRepository(CozinemaDbContext context) : IUserRepository
{
    public Task<User?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken) =>
        context.Users.SingleOrDefaultAsync(user => user.GoogleSubject == googleSubject, cancellationToken);

    // Both sides in lowercase by the database, so they follow the same rules.
    public async Task<IReadOnlyList<User>> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        await context.Users
            .FromSql($"SELECT * FROM users WHERE lower(email) = lower({email})")
            .ToListAsync(cancellationToken);

    public Task<bool> AnyAdministratorAsync(CancellationToken cancellationToken) =>
        context.Users.AnyAsync(user => user.Role == Role.Administrator, cancellationToken);

    public void Add(User user) => context.Users.Add(user);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    public Task DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.Where(user => user.Id == userId).ExecuteDeleteAsync(cancellationToken);
}
