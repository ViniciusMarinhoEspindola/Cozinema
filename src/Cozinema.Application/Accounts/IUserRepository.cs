using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

public interface IUserRepository
{
    Task<User?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken);

    Task<bool> AnyAdministratorAsync(CancellationToken cancellationToken);

    void Add(User user);

    Task SaveAsync(CancellationToken cancellationToken);
}
