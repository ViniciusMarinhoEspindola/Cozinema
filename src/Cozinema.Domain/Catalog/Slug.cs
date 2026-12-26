using System.Text.RegularExpressions;

namespace Cozinema.Domain.Catalog;

/// <summary>Public identifier used in URLs: lowercase letters, digits and single hyphens.</summary>
public sealed partial record Slug
{
    public const int MaxLength = 100;

    private Slug(string value) => Value = value;

    public string Value { get; }

    public static Result<Slug> Create(string value) =>
        value.Length <= MaxLength && Format().IsMatch(value)
            ? new Slug(value)
            : new DomainError(
                "slug.invalid",
                $"A slug has up to {MaxLength} lowercase letters, digits and single hyphens.");

    public override string ToString() => Value;

    // \z instead of $, which would accept a line break at the end.
    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Format();
}
