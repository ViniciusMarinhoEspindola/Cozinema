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
        if (Check(name, originalName, type, year) is { } error)
        {
            return error;
        }

        return new Title(Guid.CreateVersion7(), slug, name.Trim(), Text.Clean(originalName), type, isAnime, year);
    }

    /// <param name="isVisible">True when the title is on the site, where a new slug would break links.</param>
    public Result<Title> Update(
        Slug slug,
        string name,
        TitleType type,
        bool isAnime,
        string? originalName,
        int? year,
        bool isVisible)
    {
        if (Check(name, originalName, type, year) is { } error)
        {
            return error;
        }

        if (isVisible && slug != Slug)
        {
            return new DomainError("title.slug.locked", "The slug of a title that is on the site does not change.");
        }

        if (type != TitleType.Series && _episodes.Count > 0)
        {
            return new DomainError("title.type.has_episodes", "Only a series has episodes.");
        }

        Slug = slug;
        Name = name.Trim();
        OriginalName = Text.Clean(originalName);
        Type = type;
        IsAnime = isAnime;
        Year = year;
        return this;
    }

    public Result<Episode> AddEpisode(int season, int number)
    {
        if (Type != TitleType.Series)
        {
            return new DomainError("episode.title_not_series", "Only a series has episodes.");
        }

        if (CheckEpisode(season, number) is { } error)
        {
            return error;
        }

        var added = new Episode(Guid.CreateVersion7(), Id, season, number);
        _episodes.Add(added);
        return added;
    }

    /// <param name="episode">One of the episodes of this title.</param>
    /// <param name="season">New season.</param>
    /// <param name="number">New number in the season.</param>
    public Result<Episode> ChangeEpisode(Episode episode, int season, int number)
    {
        if (CheckEpisode(season, number, episode) is { } error)
        {
            return error;
        }

        episode.Change(season, number);
        return episode;
    }

    private static DomainError? Check(string name, string? originalName, TitleType type, int? year) =>
        Text.CheckRequired(name, MaxNameLength, "title.name")
        ?? Text.CheckOptional(originalName, MaxNameLength, "title.original_name")
        ?? Text.CheckEnum(type, "title.type")
        ?? (year < MinYear ? new DomainError("title.year.invalid", $"The year is {MinYear} or later.") : null);

    private DomainError? CheckEpisode(int season, int number, Episode? changed = null) =>
        season < 1 ? new DomainError("episode.season.invalid", "The season starts at 1.")
        : number < 1 ? new DomainError("episode.number.invalid", "The number starts at 1.")
        : _episodes.Exists(episode => episode != changed && episode.Season == season && episode.Number == number)
            ? new DomainError("episode.duplicate", "The title already has this episode.")
        : null;
}
