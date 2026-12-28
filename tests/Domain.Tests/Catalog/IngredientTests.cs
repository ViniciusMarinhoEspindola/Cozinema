using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class IngredientTests
{
    [Fact]
    public void An_update_replaces_every_field()
    {
        var ingredient = Ingredient.Create("Sauce", [Allergen.Soy], allergensReviewed: false).ShouldSucceed();
        var id = ingredient.Id;

        ingredient.Update(" Bread ", [Allergen.Eggs, Allergen.Cereals, Allergen.Eggs], allergensReviewed: true)
            .ShouldSucceed();

        Assert.Equal((id, "Bread", true), (ingredient.Id, ingredient.Name, ingredient.AllergensReviewed));
        Assert.Equal(new[] { Allergen.Eggs, Allergen.Cereals }.Order(), ingredient.Allergens);
    }

    [Fact]
    public void An_invalid_ingredient_is_refused_and_changes_nothing()
    {
        var ingredient = Ingredient.Create("Sauce", [Allergen.Soy], allergensReviewed: true).ShouldSucceed();

        Ingredient.Create(" ", [], false).ShouldFail("ingredient.name.required");
        ingredient.Update(" ", [], false).ShouldFail("ingredient.name.required");
        ingredient.Update(new string('a', Ingredient.MaxNameLength + 1), [], false)
            .ShouldFail("ingredient.name.too_long");
        ingredient.Update("Bread", [(Allergen)999], false).ShouldFail("ingredient.allergens.invalid");

        Assert.Equal(("Sauce", true), (ingredient.Name, ingredient.AllergensReviewed));
        Assert.Equal([Allergen.Soy], ingredient.Allergens);
    }
}
