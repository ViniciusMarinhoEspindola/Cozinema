using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class AllergenTests
{
    [Fact]
    public void An_ingredient_without_review_is_not_the_same_as_one_without_allergens()
    {
        Assert.False(Ingredient.Create("Sample", [], allergensReviewed: false).ShouldSucceed().AllergensReviewed);
        Assert.True(Ingredient.Create("Sample", [], allergensReviewed: true).ShouldSucceed().AllergensReviewed);
    }

    [Fact]
    public void An_ingredient_lists_each_allergen_once() =>
        Assert.Equal(
            [Allergen.Eggs, Allergen.Milk],
            Ingredient.Create("Sample", [Allergen.Milk, Allergen.Eggs, Allergen.Milk], true).ShouldSucceed().Allergens);

    [Fact]
    public void Ingredient_name_is_required_and_has_a_limit()
    {
        Ingredient.Create(" ", [], true).ShouldFail("ingredient.name.required");
        Ingredient.Create(new string('a', Ingredient.MaxNameLength + 1), [], true)
            .ShouldFail("ingredient.name.too_long");
    }

    [Fact]
    public void The_summary_is_complete_when_every_ingredient_was_reviewed()
    {
        var summary = AllergenSummary.From(
            [new([Allergen.Milk], true), new([], true), new([Allergen.Eggs, Allergen.Milk], true)]);

        Assert.Equal(AllergenReviewStatus.Complete, summary.ReviewStatus);
        Assert.Equal([Allergen.Eggs, Allergen.Milk], summary.Contains);
    }

    [Fact]
    public void One_ingredient_without_review_makes_the_summary_incomplete_and_keeps_the_known_allergens()
    {
        var summary = AllergenSummary.From(
            [new([Allergen.Milk], true), new([Allergen.Cereals], false), new([], true)]);

        Assert.Equal(AllergenReviewStatus.Incomplete, summary.ReviewStatus);
        Assert.Equal([Allergen.Cereals, Allergen.Milk], summary.Contains);
    }

    [Fact]
    public void Without_ingredients_the_summary_is_incomplete() =>
        Assert.Equal(AllergenReviewStatus.Incomplete, AllergenSummary.From([]).ReviewStatus);
}
