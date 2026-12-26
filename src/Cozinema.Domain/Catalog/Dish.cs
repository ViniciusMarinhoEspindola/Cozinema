namespace Cozinema.Domain.Catalog;

/// <summary>The dish seen on screen. It exists once and can have many recipes.</summary>
public sealed class Dish
{
    public const int MaxNameLength = 200;
    public const int MaxSearchTermsLength = 500;

    private readonly List<Appearance> _appearances = [];

    private Dish(Guid id, Slug slug, string name, DishCategory category, Slug illustration, string? searchTerms)
    {
        Id = id;
        Slug = slug;
        Name = name;
        Category = category;
        Illustration = illustration;
        SearchTerms = searchTerms;
    }

    public Guid Id { get; private set; }

    public Slug Slug { get; private set; }

    public string Name { get; private set; }

    public DishCategory Category { get; private set; }

    /// <summary>Key of an illustration that ships with the site. Never a file sent by someone.</summary>
    public Slug Illustration { get; private set; }

    /// <summary>Extra words for the search. Never shown.</summary>
    public string? SearchTerms { get; private set; }

    public IReadOnlyCollection<Appearance> Appearances => _appearances.AsReadOnly();

    public static Result<Dish> Create(
        Slug slug,
        string name,
        DishCategory category,
        Slug illustration,
        string? searchTerms = null)
    {
        var error = Text.CheckRequired(name, MaxNameLength, "dish.name")
            ?? Text.CheckOptional(searchTerms, MaxSearchTermsLength, "dish.search_terms");
        if (error is not null)
        {
            return error;
        }

        return new Dish(Guid.CreateVersion7(), slug, name.Trim(), category, illustration, Text.Clean(searchTerms));
    }

    /// <param name="title">Movie or series where the dish appears.</param>
    /// <param name="episode">Null for a movie, or when the episode has no confirmed source.</param>
    /// <param name="scene">Short description. It may contain spoilers.</param>
    /// <param name="mediaVersion">Version the time refers to, such as an extended cut.</param>
    public Result<Appearance> AddAppearance(
        Title title,
        Episode? episode = null,
        string? scene = null,
        string? mediaVersion = null)
    {
        if (episode is not null && episode.TitleId != title.Id)
        {
            return new DomainError("appearance.episode_from_another_title", "The episode belongs to another title.");
        }

        var error = Text.CheckOptional(scene, Appearance.MaxSceneLength, "appearance.scene")
            ?? Text.CheckOptional(mediaVersion, Appearance.MaxMediaVersionLength, "appearance.media_version");
        if (error is not null)
        {
            return error;
        }

        var added = new Appearance(
            Guid.CreateVersion7(), Id, title.Id, episode?.Id, Text.Clean(scene), Text.Clean(mediaVersion));
        _appearances.Add(added);
        return added;
    }
}
