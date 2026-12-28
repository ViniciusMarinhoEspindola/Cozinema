using Cozinema.Domain;
using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

/// <summary>What Google says about who signed in.</summary>
public sealed record GoogleProfile(string Subject, string Email, bool EmailVerified, string? Name);

/// <param name="Email">Becomes administrator at sign-in while there is none. Null turns this off.</param>
public sealed record FirstAdministrator(string? Email);

public sealed class SignInHandler(IUserRepository users, FirstAdministrator firstAdministrator, TimeProvider clock)
{
    /// <returns>The account, created on the first time.</returns>
    public async Task<Result<User>> HandleAsync(GoogleProfile profile, CancellationToken cancellationToken)
    {
        var known = await users.FindByGoogleSubjectAsync(profile.Subject, cancellationToken);
        var result = known is null
            ? User.Create(profile.Subject, profile.Email, profile.Name, clock.GetUtcNow())
            : known.UpdateProfile(profile.Email, profile.Name);
        if (!result.IsSuccess)
        {
            return result;
        }

        var user = result.Value;
        if (known is null)
        {
            users.Add(user);
        }

        if (profile.EmailVerified
            && string.Equals(user.Email, firstAdministrator.Email?.Trim(), StringComparison.OrdinalIgnoreCase)
            && !await users.AnyAdministratorAsync(cancellationToken))
        {
            user.ChangeRole(Role.Administrator);
        }

        await users.SaveAsync(cancellationToken);
        return user;
    }
}
