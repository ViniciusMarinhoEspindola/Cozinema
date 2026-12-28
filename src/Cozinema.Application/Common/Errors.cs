using Cozinema.Domain;
using FluentValidation.Results;

namespace Cozinema.Application.Common;

public static class Errors
{
    /// <summary>Also used for what exists but is not public, so nobody learns that it exists.</summary>
    public static readonly DomainError NotFound = new("not_found", "The resource does not exist or is not public.");

    public static readonly DomainError EditConflict =
        new RefusedByState("edit_conflict", "Someone else changed the item after it was read.");

    public static readonly DomainError AlreadyExists =
        new RefusedByState("already_exists", "Another item already has this name or number.");

    public static readonly DomainError InUse = new RefusedByState("in_use", "Something else needs the item.");
}

/// <summary>The request is valid, but the data as it is now does not allow it.</summary>
/// <param name="Field">Field that would have to be different, if there is one.</param>
public sealed record RefusedByState(string Code, string Message, string? Field = null) : DomainError(Code, Message);

/// <param name="Fields">Messages of each invalid field.</param>
public sealed record InvalidRequest(IDictionary<string, string[]> Fields)
    : DomainError("invalid_request", "The request has invalid fields.")
{
    public static InvalidRequest From(ValidationResult result) => new(result.ToDictionary());
}
