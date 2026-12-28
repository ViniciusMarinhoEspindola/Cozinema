namespace Cozinema.Domain.Accounts;

/// <summary>Someone who signed in with Google. The account is recognized by the subject, never by the email.</summary>
public sealed class User
{
    // Limit of the "sub" claim in OpenID Connect.
    public const int MaxGoogleSubjectLength = 255;
    public const int MaxEmailLength = 320;
    public const int MaxDisplayNameLength = 100;

    /// <summary>For an account without a name. The email is not used, because it would become visible.</summary>
    public const string DefaultDisplayName = "Membro";

    private User(Guid id, string googleSubject, string email, string displayName, DateTimeOffset createdAt)
    {
        Id = id;
        GoogleSubject = googleSubject;
        Email = email;
        DisplayName = displayName;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string GoogleSubject { get; private set; }

    /// <summary>Only shown to its owner.</summary>
    public string Email { get; private set; }

    public string DisplayName { get; private set; }

    public Role Role { get; private set; } = Role.Member;

    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<User> Create(
        string googleSubject, string email, string? displayName, DateTimeOffset createdAt)
    {
        var error = Text.CheckRequired(googleSubject, MaxGoogleSubjectLength, "user.google_subject")
            ?? CheckEmail(email);
        if (error is not null)
        {
            return error;
        }

        // The database only stores UTC.
        return new User(
            Guid.CreateVersion7(), googleSubject, email.Trim(), NameFrom(displayName), createdAt.ToUniversalTime());
    }

    /// <summary>Follows what changed in the Google account.</summary>
    public Result<User> UpdateProfile(string email, string? displayName)
    {
        if (CheckEmail(email) is { } error)
        {
            return error;
        }

        Email = email.Trim();
        DisplayName = NameFrom(displayName);
        return this;
    }

    public void ChangeRole(Role role) => Role = role;

    private static DomainError? CheckEmail(string email) =>
        Text.CheckRequired(email, MaxEmailLength, "user.email");

    // Nobody can fix the name during a login, so a long one is cut instead of refused.
    private static string NameFrom(string? displayName)
    {
        var name = Text.Clean(displayName) ?? DefaultDisplayName;
        if (name.Length <= MaxDisplayNameLength)
        {
            return name;
        }

        // An emoji can take two characters. Half of one is not valid text.
        var length = char.IsHighSurrogate(name[MaxDisplayNameLength - 1])
            ? MaxDisplayNameLength - 1
            : MaxDisplayNameLength;
        return name[..length].TrimEnd();
    }
}
