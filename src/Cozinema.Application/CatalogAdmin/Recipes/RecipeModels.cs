using Cozinema.Application.Catalog;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Recipes;

/// <summary>Everything that a person fills in. Saving replaces all of it.</summary>
/// <param name="ContainsAlcohol">True for any main ingredient with alcohol, even when it is cooked.</param>
/// <param name="Ingredients">In order. A draft may have none.</param>
/// <param name="Steps">In order. A draft may have none.</param>
public record RecipeInput(
    string Name,
    string? Description,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    bool ContainsAlcohol,
    IReadOnlyList<RecipeIngredientInput> Ingredients,
    IReadOnlyList<RecipeStepInput> Steps);

/// <param name="DishId">The dish of a recipe never changes.</param>
public sealed record NewRecipeInput(
    Guid DishId,
    string Name,
    string? Description,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    bool ContainsAlcohol,
    IReadOnlyList<RecipeIngredientInput> Ingredients,
    IReadOnlyList<RecipeStepInput> Steps)
    : RecipeInput(Name, Description, Servings, Minutes, Difficulty, ContainsAlcohol, Ingredients, Steps);

/// <param name="Quantity">Null means "to taste".</param>
/// <param name="Unit">Null for things that are counted.</param>
/// <param name="Note">Detail such as "chopped".</param>
/// <param name="Substitute">What to use instead.</param>
public sealed record RecipeIngredientInput(
    Guid IngredientId, decimal? Quantity, Unit? Unit, string? Note, string? Substitute);

public sealed record RecipeStepInput(string Text, int? TimerSeconds);

/// <param name="DraftEditedAt">Last edit that is not on the site. Null when there is none.</param>
public sealed record AdminRecipeItem(
    Guid Id, string Name, string DishName, RecipeStatus Status, DateTimeOffset? DraftEditedAt);

/// <param name="Version">Goes back when archiving.</param>
/// <param name="Published">What is on the site, or was when it was archived. Null if it was never published.</param>
/// <param name="Draft">Changes that are not on the site. Null when there are none.</param>
public sealed record AdminRecipe(
    Guid Id,
    uint Version,
    RecipeStatus Status,
    AdminRecipeDish Dish,
    AdminRecipeContent? Published,
    AdminRecipeDraft? Draft);

/// <param name="HasScene">Without a scene, the dish stays out of the site even with a published recipe.</param>
public sealed record AdminRecipeDish(Guid Id, string Name, bool HasScene);

/// <param name="Version">Goes back when saving, discarding or publishing.</param>
public sealed record AdminRecipeDraft(uint Version, DateTimeOffset EditedAt, AdminRecipeContent Content);

public sealed record AdminRecipeContent(
    string Name,
    string? Description,
    int Servings,
    int Minutes,
    Difficulty Difficulty,
    bool ContainsAlcohol,
    RecipeAllergens Allergens,
    IReadOnlyList<AdminRecipeIngredient> Ingredients,
    IReadOnlyList<RecipeStepDetails> Steps);

public sealed record AdminRecipeIngredient(
    Guid IngredientId, string Name, decimal? Quantity, Unit? Unit, string? Note, string? Substitute);
