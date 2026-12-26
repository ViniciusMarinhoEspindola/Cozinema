using Cozinema.Domain;
using FluentValidation.Results;

namespace Cozinema.Application.Common;

public static class Errors
{
    /// <summary>Also used for what exists but is not public, so nobody learns that it exists.</summary>
    public static readonly DomainError NotFound = new("not_found", "The resource does not exist or is not public.");
}

/// <param name="Fields">Messages of each invalid field.</param>
public sealed record InvalidRequest(IDictionary<string, string[]> Fields)
    : DomainError("invalid_request", "The request has invalid fields.")
{
    public static InvalidRequest From(ValidationResult result) => new(result.ToDictionary());
}
