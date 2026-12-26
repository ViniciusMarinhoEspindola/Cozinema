namespace Cozinema.Domain.Catalog;

public enum AllergenReviewStatus
{
    Incomplete,
    Complete,
}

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

    /// <param name="ingredients">Allergens of each ingredient. Null means that nobody reviewed the ingredient.</param>
    public static AllergenSummary From(IReadOnlyCollection<IReadOnlyCollection<Allergen>?> ingredients)
    {
        // One ingredient without review is enough. Without ingredients, nothing was reviewed.
        var complete = ingredients.Count > 0 && ingredients.All(allergens => allergens is not null);

        return new AllergenSummary(
            complete ? AllergenReviewStatus.Complete : AllergenReviewStatus.Incomplete,
            [.. ingredients.SelectMany(allergens => allergens ?? []).Distinct().Order()]);
    }
}
