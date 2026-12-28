using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Accounts;

internal sealed class UserRepository(CozinemaDbContext context) : IUserRepository
{
    public Task<User?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken) =>
        context.Users.SingleOrDefaultAsync(user => user.GoogleSubject == googleSubject, cancellationToken);

    public Task<bool> AnyAdministratorAsync(CancellationToken cancellationToken) =>
        context.Users.AnyAsync(user => user.Role == Role.Administrator, cancellationToken);

    public void Add(User user) => context.Users.Add(user);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
