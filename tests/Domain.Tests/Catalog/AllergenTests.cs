using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class AllergenTests
{
    [Fact]
    public void An_ingredient_without_review_is_not_the_same_as_one_without_allergens()
    {
        Assert.Null(Ingredient.Create("Sample", allergens: null).ShouldSucceed().Allergens);
        Assert.Equal([], Ingredient.Create("Sample", []).ShouldSucceed().Allergens);
    }

    [Fact]
    public void An_ingredient_lists_each_allergen_once() =>
        Assert.Equal(
            [Allergen.Eggs, Allergen.Milk],
            Ingredient.Create("Sample", [Allergen.Milk, Allergen.Eggs, Allergen.Milk]).ShouldSucceed().Allergens);

    [Fact]
    public void Ingredient_name_is_required_and_has_a_limit()
    {
        Ingredient.Create(" ", []).ShouldFail("ingredient.name.required");
        Ingredient.Create(new string('a', Ingredient.MaxNameLength + 1), []).ShouldFail("ingredient.name.too_long");
    }

    [Fact]
    public void The_summary_is_complete_when_every_ingredient_was_reviewed()
    {
        var summary = AllergenSummary.From([[Allergen.Milk], [], [Allergen.Eggs, Allergen.Milk]]);

        Assert.Equal(AllergenReviewStatus.Complete, summary.ReviewStatus);
        Assert.Equal([Allergen.Eggs, Allergen.Milk], summary.Contains);
    }

    [Fact]
    public void One_ingredient_without_review_makes_the_summary_incomplete_and_keeps_the_known_allergens()
    {
        var summary = AllergenSummary.From([[Allergen.Milk], null, []]);

        Assert.Equal(AllergenReviewStatus.Incomplete, summary.ReviewStatus);
        Assert.Equal([Allergen.Milk], summary.Contains);
    }

    [Fact]
    public void Without_ingredients_the_summary_is_incomplete() =>
        Assert.Equal(AllergenReviewStatus.Incomplete, AllergenSummary.From([]).ReviewStatus);
}
