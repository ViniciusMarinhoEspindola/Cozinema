using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

public interface IUserRepository
{
    Task<User?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken);

    /// <summary>Accounts with this email, in any letter case.</summary>
    Task<IReadOnlyList<User>> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<bool> AnyAdministratorAsync(CancellationToken cancellationToken);

    void Add(User user);

    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Takes effect immediately, without <see cref="SaveAsync"/>.</summary>
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken);
}
