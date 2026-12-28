using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

/// <summary>What its owner sees.</summary>
public sealed record AccountDetails(string DisplayName, string Email, Role Role);

/// <summary>Everything the site keeps about a person. New personal data must be added here.</summary>
public sealed record AccountExport(
    Guid Id, string GoogleSubject, string Email, string DisplayName, Role Role, DateTimeOffset CreatedAt);
