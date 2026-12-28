namespace Cozinema.Domain.Catalog;

/// <summary>What a recipe says about one ingredient, already checked.</summary>
public sealed record IngredientLine
{
    private IngredientLine(Guid ingredientId, decimal? quantity, Unit? unit, string? note, string? substitute)
    {
        IngredientId = ingredientId;
        Quantity = quantity;
        Unit = unit;
        Note = note;
        Substitute = substitute;
    }

    public Guid IngredientId { get; }

    public decimal? Quantity { get; }

    public Unit? Unit { get; }

    public string? Note { get; }

    public string? Substitute { get; }

    /// <param name="ingredient">Ingredient from the catalog.</param>
    /// <param name="quantity">Null means "to taste".</param>
    /// <param name="unit">Null for things that are counted.</param>
    /// <param name="note">Detail such as "chopped".</param>
    /// <param name="substitute">What to use instead.</param>
    public static Result<IngredientLine> Create(
        Ingredient ingredient,
        decimal? quantity = null,
        Unit? unit = null,
        string? note = null,
        string? substitute = null)
    {
        if (quantity is { } value
            && (value is <= 0 or > RecipeIngredient.MaxQuantity
                || decimal.Round(value, RecipeIngredient.QuantityDecimals) != value))
        {
            return new DomainError(
                "recipe_ingredient.quantity.invalid",
                $"The quantity is empty, or positive with up to {RecipeIngredient.QuantityDecimals} decimals.");
        }

        if (unit is not null && quantity is null)
        {
            return new DomainError("recipe_ingredient.unit.without_quantity", "A unit needs a quantity.");
        }

        var error = (unit is { } known ? Text.CheckEnum(known, "recipe_ingredient.unit") : null)
            ?? Text.CheckOptional(note, RecipeIngredient.MaxNoteLength, "recipe_ingredient.note")
            ?? Text.CheckOptional(
                substitute, RecipeIngredient.MaxSubstituteLength, "recipe_ingredient.substitute");
        return error is not null
            ? error
            : new IngredientLine(ingredient.Id, quantity, unit, Text.Clean(note), Text.Clean(substitute));
    }

    internal static IngredientLine From(RecipeIngredient item) =>
        new(item.IngredientId, item.Quantity, item.Unit, item.Note, item.Substitute);
}
