namespace Cozinema.Domain.Catalog;

public sealed class Ingredient
{
    public const int MaxNameLength = 200;

    private Ingredient(Guid id, string name, IReadOnlyList<Allergen>? allergens)
    {
        Id = id;
        Name = name;
        Allergens = allergens;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Null means that nobody reviewed it. Empty means reviewed, with no allergen from the list.</summary>
    public IReadOnlyList<Allergen>? Allergens { get; private set; }

    public static Result<Ingredient> Create(string name, IReadOnlyCollection<Allergen>? allergens)
    {
        if (Text.CheckRequired(name, MaxNameLength, "ingredient.name") is { } error)
        {
            return error;
        }

        return new Ingredient(
            Guid.CreateVersion7(),
            name.Trim(),
            allergens is null ? null : [.. allergens.Distinct().Order()]);
    }
}
