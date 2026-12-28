using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

/// <summary>What its owner sees.</summary>
public sealed record AccountDetails(string DisplayName, string Email, Role Role);
