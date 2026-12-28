namespace Cozinema.Domain;

internal static class Text
{
    public static DomainError? CheckRequired(string value, int maxLength, string field) =>
        string.IsNullOrWhiteSpace(value)
            ? new DomainError($"{field}.required", $"'{field}' is required.")
            : CheckOptional(value, maxLength, field);

    public static DomainError? CheckOptional(string? value, int maxLength, string field) =>
        value?.Trim().Length > maxLength
            ? new DomainError($"{field}.too_long", $"'{field}' has more than {maxLength} characters.")
        : value?.Contains('\0', StringComparison.Ordinal) == true
            ? new DomainError($"{field}.invalid", $"'{field}' has a character that cannot be stored.")
        : null;

    /// <summary>A number out of the list can become an enum in C#.</summary>
    public static DomainError? CheckEnum<T>(T value, string field)
        where T : struct, Enum =>
        Enum.IsDefined(value) ? null : new DomainError($"{field}.invalid", $"'{field}' has an unknown value.");

    /// <summary>Blank text means "not informed", so it is stored as null.</summary>
    public static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
