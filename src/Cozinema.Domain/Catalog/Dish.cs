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
        if (Check(name, category, searchTerms) is { } error)
        {
            return error;
        }

        return new Dish(Guid.CreateVersion7(), slug, name.Trim(), category, illustration, Text.Clean(searchTerms));
    }

    /// <param name="isVisible">True when the dish is on the site, where a new slug would break links.</param>
    public Result<Dish> Update(
        Slug slug,
        string name,
        DishCategory category,
        Slug illustration,
        string? searchTerms,
        bool isVisible)
    {
        if (Check(name, category, searchTerms) is { } error)
        {
            return error;
        }

        if (isVisible && slug != Slug)
        {
            return new DomainError("dish.slug.locked", "The slug of a dish that is on the site does not change.");
        }

        Slug = slug;
        Name = name.Trim();
        Category = category;
        Illustration = illustration;
        SearchTerms = Text.Clean(searchTerms);
        return this;
    }

    /// <param name="title">Movie or series where the dish appears.</param>
    /// <param name="episode">Null for a movie, or when the episode has no confirmed source.</param>
    /// <param name="scene">Short description. It may contain spoilers.</param>
    /// <param name="mediaVersion">Version the time refers to, such as an extended cut.</param>
    /// <param name="startsAtSeconds">It stays out of the site until someone verifies it.</param>
    public Result<Appearance> AddAppearance(
        Title title,
        Episode? episode = null,
        string? scene = null,
        string? mediaVersion = null,
        int? startsAtSeconds = null)
    {
        if (Appearance.Check(title, episode, scene, mediaVersion, startsAtSeconds) is { } error)
        {
            return error;
        }

        var added = new Appearance(
            Guid.CreateVersion7(),
            Id,
            title.Id,
            episode?.Id,
            Text.Clean(scene),
            Text.Clean(mediaVersion),
            startsAtSeconds);

        // Someone who did not get the answer sends it again.
        if (_appearances.Any(added.HasSameContent))
        {
            return new DomainError("appearance.duplicate", "The dish already has the same scene.");
        }

        _appearances.Add(added);
        return added;
    }

    private static DomainError? Check(string name, DishCategory category, string? searchTerms) =>
        Text.CheckRequired(name, MaxNameLength, "dish.name")
        ?? Text.CheckEnum(category, "dish.category")
        ?? Text.CheckOptional(searchTerms, MaxSearchTermsLength, "dish.search_terms");
}
