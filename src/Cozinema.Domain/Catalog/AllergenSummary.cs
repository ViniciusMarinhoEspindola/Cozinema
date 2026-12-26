namespace Cozinema.Domain.Catalog;

public enum AllergenReviewStatus
{
    Incomplete,
    Complete,
}

/// <param name="Allergens">Allergens known so far.</param>
/// <param name="Reviewed">Whether the list is complete.</param>
public sealed record IngredientAllergens(IReadOnlyCollection<Allergen> Allergens, bool Reviewed);

/// <summary>What is known about the allergens of a recipe.</summary>
public sealed record AllergenSummary
{
    private AllergenSummary(AllergenReviewStatus reviewStatus, IReadOnlyList<Allergen> contains)
    {
        ReviewStatus = reviewStatus;
        Contains = contains;
    }

    public AllergenReviewStatus ReviewStatus { get; }

    /// <summary>Known allergens, also present when the review is incomplete.</summary>
    public IReadOnlyList<Allergen> Contains { get; }

    public static AllergenSummary From(IReadOnlyCollection<IngredientAllergens> ingredients)
    {
        // One ingredient without review is enough. Without ingredients, nothing was reviewed.
        var complete = ingredients.Count > 0 && ingredients.All(ingredient => ingredient.Reviewed);

        return new AllergenSummary(
            complete ? AllergenReviewStatus.Complete : AllergenReviewStatus.Incomplete,
            [.. ingredients.SelectMany(ingredient => ingredient.Allergens).Distinct().Order()]);
    }
}
