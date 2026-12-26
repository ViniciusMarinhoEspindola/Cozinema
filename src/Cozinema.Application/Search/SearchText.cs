using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Cozinema.Application.Search;

/// <summary>What a person typed, split into words, season and episode.</summary>
public sealed partial class SearchText
{
    /// <summary>In shorter words, one different letter already makes another word.</summary>
    public const int MinApproximateLength = 4;

    private const char FirstCombiningAccent = '\u0300';
    private const char LastCombiningAccent = '\u036F';

    private static readonly char[] Punctuation = [.. ",;:.!?()[]\"“”-–—"];

    private static readonly HashSet<string> EmptyWords =
        ["receita", "de", "do", "da", "o", "a", "filme", "serie", "anime", "episodio", "temporada"];

    private SearchText(IReadOnlyList<string> words, int? season, int? episode)
    {
        Words = words;
        Season = season;
        Episode = episode;
    }

    /// <summary>Lowercase and without the accents of Portuguese. All of them must be found.</summary>
    public IReadOnlyList<string> Words { get; }

    public int? Season { get; }

    public int? Episode { get; }

    public static SearchText Parse(string? text)
    {
        int? season = null;
        int? episode = null;
        var rest = EpisodeFormat().Replace(Normalize(text ?? ""), match =>
        {
            var foundSeason = Number(match.Groups["season"]);
            var foundEpisode = Number(match.Groups["episode"]);

            // A second season or episode is not one more filter, so it stays as text.
            if ((foundSeason is not null && season is not null) || (foundEpisode is not null && episode is not null))
            {
                return match.Value;
            }

            season ??= foundSeason;
            episode ??= foundEpisode;
            return "";
        });

        var all = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();
        var words = all.Where(word => !EmptyWords.Contains(word)).ToList();

        // A search for just "anime" would otherwise become a search for everything.
        return new SearchText(words.Count == 0 && season is null && episode is null ? all : words, season, episode);
    }

    private static int? Number(Group group) =>
        group.Success ? int.Parse(group.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture) : null;

    private static string Normalize(string text)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (char.IsWhiteSpace(character) || char.IsControl(character))
            {
                clean.Append(' ');
            }
            else if (character is < FirstCombiningAccent or > LastCombiningAccent)
            {
                clean.Append(WithoutAccent(char.ToLowerInvariant(character)));
            }
        }

        var words = clean.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var trimmed = words.Select(word => word.Trim(Punctuation)).Where(word => word.Length > 0).ToArray();

        // Punctuation alone is still text. Without this, a search for "?" would list everything.
        return string.Join(' ', trimmed.Length > 0 ? trimmed : words);
    }

    // Only what Portuguese uses, enough to recognize "série" and "episódio". The database handles the rest.
    // string.Normalize does nothing without ICU, as in the container, and fails with invalid characters.
    private static char WithoutAccent(char character) => character switch
    {
        'á' or 'à' or 'â' or 'ã' or 'ä' => 'a',
        'é' or 'è' or 'ê' or 'ë' => 'e',
        'í' or 'ì' or 'î' or 'ï' => 'i',
        'ó' or 'ò' or 'ô' or 'õ' or 'ö' => 'o',
        'ú' or 'ù' or 'û' or 'ü' => 'u',
        'ç' => 'c',
        _ => character,
    };

    // "t5 e9", "t5e9", "s5e9", "5x09", "temporada 5 episodio 9", or only one of the two.
    [GeneratedRegex(
        """
        (?<!\S)
        (?:
            (?: [ts] | temporada[ ] ) (?<season>[0-9]{1,4}) [ ]? (?: e | episodio[ ] ) (?<episode>[0-9]{1,4})
          | (?<season>[0-9]{1,4}) x (?<episode>[0-9]{1,4})
          | (?: [ts] | temporada[ ] ) (?<season>[0-9]{1,4})
          | (?: e | episodio[ ] ) (?<episode>[0-9]{1,4})
        )
        (?!\S)
        """,
        RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex EpisodeFormat();
}
