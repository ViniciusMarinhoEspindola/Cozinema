using System.Text.Json.Serialization;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.Catalog;

public sealed record TitleSummary(string Slug, string Name, TitleType Type, bool IsAnime, int? Year);

public sealed record TitleDetails(
    string Slug,
    string Name,
    string? OriginalName,
    TitleType Type,
    bool IsAnime,
    int? Year,
    PagedList<DishSummary> Dishes);

public sealed record DishSummary(string Slug, string Name, DishCategory Category, string Illustration);

public sealed record DishDetails(
    string Slug,
    string Name,
    DishCategory Category,
    string Illustration,
    IReadOnlyList<AppearanceDetails> Appearances,
    IReadOnlyList<RecipeSummary> Recipes);

/// <param name="Title">Movie or series.</param>
/// <param name="Season">Null for a movie, or when the episode is not confirmed.</param>
/// <param name="Episode">Null for a movie, or when the episode is not confirmed.</param>
/// <param name="Scene">It may contain spoilers.</param>
/// <param name="MediaVersion">Version the time refers to.</param>
/// <param name="StartsAtSeconds">Left out of the response unless someone verified it.</param>
public sealed record AppearanceDetails(
    TitleSummary Title,
    int? Season,
    int? Episode,
    string? Scene,
    string? MediaVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? StartsAtSeconds);

public sealed record RecipeSummary(
    Guid Id,
    string Name,
    string? Description,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    int StepCount,
    bool ContainsAlcohol);
