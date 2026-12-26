using System.Diagnostics.CodeAnalysis;

namespace Cozinema.Domain;

/// <summary>Outcome of an operation whose failure is expected. Exceptions are for the unexpected.</summary>
public sealed class Result<T>
    where T : notnull
{
    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
    }

    private Result(DomainError error) => Error = error;

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public T? Value { get; }

    public DomainError? Error { get; }

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(DomainError error) => new(error);
}
