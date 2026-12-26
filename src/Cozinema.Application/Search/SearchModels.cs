using Cozinema.Application.Catalog;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.Search;

/// <param name="Text">What was typed. Empty lists the whole catalog.</param>
public sealed record SearchRequest(
    string? Text, TitleType? Type, bool? Anime, DishCategory? Category, int Page, int PageSize)
    : PageRequest(Page, PageSize);

/// <summary>What one scene of a dish must match, all at once.</summary>
public sealed record SearchCriteria(SearchText Text, TitleType? Type, bool? Anime, DishCategory? Category);

/// <param name="Approximate">True when only a search that forgives typos found something.</param>
public sealed record SearchResults(
    IReadOnlyList<FoundDish> Items, int Page, int PageSize, int Total, bool Approximate);

/// <param name="Appearance">First scene that matched the search.</param>
public sealed record FoundDish(
    string Slug, string Name, DishCategory Category, string Illustration, FoundAppearance Appearance);

/// <summary>Without the text of the scene, which may contain spoilers.</summary>
public sealed record FoundAppearance(TitleSummary Title, int? Season, int? Episode);
