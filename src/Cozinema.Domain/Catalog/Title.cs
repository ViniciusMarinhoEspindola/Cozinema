namespace Cozinema.Domain.Catalog;

/// <summary>A movie or a series. Anime is a separate mark, because a title can be both a movie and an anime.</summary>
public sealed class Title
{
    public const int MaxNameLength = 200;

    // Year of the oldest surviving film.
    public const int MinYear = 1888;

    private readonly List<Episode> _episodes = [];

    private Title(Guid id, Slug slug, string name, string? originalName, TitleType type, bool isAnime, int? year)
    {
        Id = id;
        Slug = slug;
        Name = name;
        OriginalName = originalName;
        Type = type;
        IsAnime = isAnime;
        Year = year;
    }

    public Guid Id { get; private set; }

    public Slug Slug { get; private set; }

    public string Name { get; private set; }

    public string? OriginalName { get; private set; }

    public TitleType Type { get; private set; }

    public bool IsAnime { get; private set; }

    /// <summary>Null when there is no confirmed source.</summary>
    public int? Year { get; private set; }

    public IReadOnlyCollection<Episode> Episodes => _episodes.AsReadOnly();

    public static Result<Title> Create(
        Slug slug,
        string name,
        TitleType type,
        bool isAnime,
        string? originalName = null,
        int? year = null)
    {
        var error = Text.CheckRequired(name, MaxNameLength, "title.name")
            ?? Text.CheckOptional(originalName, MaxNameLength, "title.original_name");
        if (error is not null)
        {
            return error;
        }

        if (year < MinYear)
        {
            return new DomainError("title.year.invalid", $"The year is {MinYear} or later.");
        }

        return new Title(Guid.CreateVersion7(), slug, name.Trim(), Text.Clean(originalName), type, isAnime, year);
    }

    public Result<Episode> AddEpisode(int season, int number)
    {
        if (Type != TitleType.Series)
        {
            return new DomainError("episode.title_not_series", "Only a series has episodes.");
        }

        if (season < 1 || number < 1)
        {
            return new DomainError("episode.number.invalid", "Season and number start at 1.");
        }

        if (_episodes.Exists(episode => episode.Season == season && episode.Number == number))
        {
            return new DomainError("episode.duplicate", "The title already has this episode.");
        }

        var added = new Episode(Guid.CreateVersion7(), Id, season, number);
        _episodes.Add(added);
        return added;
    }
}
