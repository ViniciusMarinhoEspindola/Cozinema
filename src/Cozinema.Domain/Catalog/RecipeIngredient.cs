namespace Cozinema.Domain.Catalog;

/// <summary>Created by <see cref="Recipe.AddIngredient"/>.</summary>
public sealed class RecipeIngredient
{
    public const int QuantityDecimals = 3;
    public const decimal MaxQuantity = 999_999.999m;
    public const int MaxNoteLength = 200;
    public const int MaxSubstituteLength = 200;

    internal RecipeIngredient(
        Guid recipeId,
        int position,
        Guid ingredientId,
        decimal? quantity,
        Unit? unit,
        string? note,
        string? substitute)
    {
        RecipeId = recipeId;
        Position = position;
        IngredientId = ingredientId;
        Quantity = quantity;
        Unit = unit;
        Note = note;
        Substitute = substitute;
    }

    public Guid RecipeId { get; private set; }

    public int Position { get; private set; }

    public Guid IngredientId { get; private set; }

    /// <summary>Null means "to taste".</summary>
    public decimal? Quantity { get; private set; }

    public Unit? Unit { get; private set; }

    public string? Note { get; private set; }

    /// <summary>Free text, so its allergens are not known.</summary>
    public string? Substitute { get; private set; }

    internal void Set(IngredientLine line)
    {
        IngredientId = line.IngredientId;
        Quantity = line.Quantity;
        Unit = line.Unit;
        Note = line.Note;
        Substitute = line.Substitute;
    }
}
