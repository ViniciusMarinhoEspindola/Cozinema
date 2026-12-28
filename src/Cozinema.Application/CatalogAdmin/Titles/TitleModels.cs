using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Titles;

/// <summary>Every field of a title that a person fills in. Saving replaces all of them.</summary>
/// <param name="Year">Null when there is no confirmed source.</param>
public sealed record TitleInput(
    string Slug, string Name, string? OriginalName, TitleType Type, bool IsAnime, int? Year);

public sealed record EpisodeInput(int Season, int Number);

public sealed record AdminTitleItem(Guid Id, string Slug, string Name, TitleType Type, bool IsAnime, int? Year);

/// <param name="Version">Goes back when saving or deleting.</param>
/// <param name="IsVisible">True when it is on the site. The slug does not change while it is.</param>
public sealed record AdminTitle(
    Guid Id,
    uint Version,
    bool IsVisible,
    string Slug,
    string Name,
    string? OriginalName,
    TitleType Type,
    bool IsAnime,
    int? Year,
    IReadOnlyList<AdminEpisode> Episodes);

/// <param name="Version">Goes back when saving or deleting.</param>
public sealed record AdminEpisode(Guid Id, uint Version, int Season, int Number);
