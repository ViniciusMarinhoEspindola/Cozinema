using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Dishes;

/// <summary>Every field of a dish that a person fills in. Saving replaces all of them.</summary>
/// <param name="Illustration">Key of an illustration that ships with the site.</param>
/// <param name="SearchTerms">Extra words for the search. Never shown.</param>
public sealed record DishInput(
    string Slug, string Name, DishCategory Category, string Illustration, string? SearchTerms);

/// <param name="EpisodeId">Null for a movie, or when the episode is not confirmed.</param>
/// <param name="Scene">It may contain spoilers.</param>
/// <param name="MediaVersion">Version the time refers to.</param>
/// <param name="StartsAtSeconds">It is on the site only after someone verifies it.</param>
public sealed record AppearanceInput(
    Guid TitleId, Guid? EpisodeId, string? Scene, string? MediaVersion, int? StartsAtSeconds);

public sealed record AdminDishItem(Guid Id, string Slug, string Name, DishCategory Category, bool IsVisible);

/// <param name="Version">Goes back when saving or deleting.</param>
/// <param name="IsVisible">True when it is on the site. The slug does not change while it is.</param>
public sealed record AdminDish(
    Guid Id,
    uint Version,
    bool IsVisible,
    string Slug,
    string Name,
    DishCategory Category,
    string Illustration,
    string? SearchTerms,
    IReadOnlyList<AdminAppearance> Appearances);

/// <param name="Version">Goes back when saving or deleting.</param>
/// <param name="VerifiedAt">Null while nobody verified the time.</param>
public sealed record AdminAppearance(
    Guid Id,
    uint Version,
    Guid TitleId,
    string TitleName,
    Guid? EpisodeId,
    int? Season,
    int? Episode,
    string? Scene,
    string? MediaVersion,
    int? StartsAtSeconds,
    TimingStatus TimingStatus,
    DateTimeOffset? VerifiedAt);
