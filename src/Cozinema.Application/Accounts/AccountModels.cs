using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

/// <summary>What its owner sees.</summary>
public sealed record AccountDetails(string DisplayName, string Email, Role Role);

/// <summary>Everything the site keeps about a person. New personal data must be added here.</summary>
public sealed record AccountExport(
    Guid Id,
    string GoogleSubject,
    string Email,
    string DisplayName,
    Role Role,
    DateTimeOffset CreatedAt,
    IReadOnlyList<VerifiedTiming> VerifiedTimings);

/// <summary>A scene time that the person verified and that is still valid.</summary>
public sealed record VerifiedTiming(
    string Dish,
    string Title,
    int? Season,
    int? Episode,
    string MediaVersion,
    int StartsAtSeconds,
    DateTimeOffset VerifiedAt);
