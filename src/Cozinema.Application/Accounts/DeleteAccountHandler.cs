namespace Cozinema.Application.Accounts;

public sealed class DeleteAccountHandler(IUserRepository users)
{
    /// <summary>Immediate and final. Deleting what is already gone is not an error.</summary>
    public Task HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        users.DeleteAsync(userId, cancellationToken);
}
