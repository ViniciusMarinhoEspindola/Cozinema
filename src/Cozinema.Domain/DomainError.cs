namespace Cozinema.Domain;

/// <param name="Code">Stable identifier, safe to compare.</param>
/// <param name="Message">Explanation for developers.</param>
public record DomainError(string Code, string Message);
