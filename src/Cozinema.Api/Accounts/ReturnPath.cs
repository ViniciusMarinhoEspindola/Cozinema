namespace Cozinema.Api.Accounts;

/// <summary>Where to go after the login. Only pages of the site, so a link cannot use the login to lead elsewhere.</summary>
internal static class ReturnPath
{
    private const string Home = "/";
    private const int MaxLength = 500;

    /// <summary>The same path when it is safe. Anything else becomes the home page.</summary>
    public static string From(string? value) =>
        value is ['/', ..]
        && value.Length <= MaxLength
        && !value.StartsWith("//", StringComparison.Ordinal)

        // Browsers read a backslash as a slash and ignore control characters.
        && !value.Any(character => character == '\\' || char.IsControl(character))
        && !IsApi(value)
            ? value
            : Home;

    // Returning to the login itself would never end.
    private static bool IsApi(string value) =>
        new PathString(value.Split('?', '#')[0]).StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
}
