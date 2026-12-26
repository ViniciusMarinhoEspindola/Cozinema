namespace Cozinema.Domain.Catalog;

public sealed class Ingredient
{
    public const int MaxNameLength = 200;

    private Ingredient(Guid id, string name, IReadOnlyList<Allergen> allergens, bool allergensReviewed)
    {
        Id = id;
        Name = name;
        Allergens = allergens;
        AllergensReviewed = allergensReviewed;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Allergens known so far. Only a finished review makes the list complete.</summary>
    public IReadOnlyList<Allergen> Allergens { get; private set; }

    /// <summary>False when the list may lack something, as in a product that changes from brand to brand.</summary>
    public bool AllergensReviewed { get; private set; }

    public static Result<Ingredient> Create(
        string name,
        IReadOnlyCollection<Allergen> allergens,
        bool allergensReviewed)
    {
        if (Text.CheckRequired(name, MaxNameLength, "ingredient.name") is { } error)
        {
            return error;
        }

        return new Ingredient(
            Guid.CreateVersion7(),
            name.Trim(),
            [.. allergens.Distinct().Order()],
            allergensReviewed);
    }
}
