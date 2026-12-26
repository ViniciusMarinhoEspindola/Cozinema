namespace Cozinema.Domain.Catalog;

internal static class Text
{
    public static DomainError? CheckRequired(string value, int maxLength, string field) =>
        string.IsNullOrWhiteSpace(value)
            ? new DomainError($"{field}.required", $"'{field}' is required.")
            : CheckOptional(value, maxLength, field);

    public static DomainError? CheckOptional(string? value, int maxLength, string field) =>
        value?.Trim().Length > maxLength
            ? new DomainError($"{field}.too_long", $"'{field}' has more than {maxLength} characters.")
            : null;

    /// <summary>Blank text means "not informed", so it is stored as null.</summary>
    public static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
