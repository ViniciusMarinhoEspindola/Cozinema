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
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? StartsAtSeconds = null);

public sealed record RecipeSummary(
    Guid Id,
    string Name,
    string? Description,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    int StepCount,
    bool ContainsAlcohol);

public sealed record RecipeDetails(
    Guid Id,
    string Name,
    string? Description,
    DishSummary Dish,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    bool ContainsAlcohol,
    RecipeAllergens Allergens,
    IReadOnlyList<RecipeIngredientDetails> Ingredients,
    IReadOnlyList<RecipeStepDetails> Steps);

/// <param name="ReviewStatus">Incomplete when at least one ingredient was not fully reviewed.</param>
/// <param name="Contains">Known allergens, also present when the review is incomplete.</param>
/// <param name="SubstitutesCovered">False while a substitute is free text: its allergens are not known.</param>
public sealed record RecipeAllergens(
    AllergenReviewStatus ReviewStatus, IReadOnlyList<Allergen> Contains, bool SubstitutesCovered)
{
    public static RecipeAllergens From(IEnumerable<IngredientAllergens> ingredients)
    {
        var summary = AllergenSummary.From([.. ingredients]);
        return new RecipeAllergens(summary.ReviewStatus, summary.Contains, SubstitutesCovered: false);
    }
}

/// <param name="Name">Name in the catalog of ingredients.</param>
/// <param name="Quantity">Null means "to taste".</param>
/// <param name="Unit">Null for things that are counted.</param>
/// <param name="Note">Detail such as "chopped".</param>
/// <param name="Substitute">What to use instead. Its allergens are not known.</param>
public sealed record RecipeIngredientDetails(
    string Name, decimal? Quantity, Unit? Unit, string? Note, string? Substitute);

public sealed record RecipeStepDetails(string Text, int? TimerSeconds);

/// <summary>A published recipe as it is stored, before the allergens are summarized.</summary>
public sealed record PublishedRecipe(
    Guid Id,
    string Name,
    string? Description,
    DishSummary Dish,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    bool ContainsAlcohol,
    IReadOnlyList<PublishedIngredient> Ingredients,
    IReadOnlyList<RecipeStepDetails> Steps);

public sealed record PublishedIngredient(RecipeIngredientDetails Details, IngredientAllergens Allergens);
