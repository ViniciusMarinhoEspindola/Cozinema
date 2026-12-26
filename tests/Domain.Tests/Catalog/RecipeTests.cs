using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class RecipeTests
{
    public static TheoryData<RecipeStatus, string, RecipeStatus?> Transitions()
    {
        var allowed = new Dictionary<(RecipeStatus, string), RecipeStatus>
        {
            [(RecipeStatus.Draft, nameof(Recipe.Submit))] = RecipeStatus.Pending,
            [(RecipeStatus.Pending, nameof(Recipe.Publish))] = RecipeStatus.Published,
            [(RecipeStatus.Pending, nameof(Recipe.Reject))] = RecipeStatus.Rejected,
            [(RecipeStatus.Published, nameof(Recipe.Archive))] = RecipeStatus.Archived,
        };

        var data = new TheoryData<RecipeStatus, string, RecipeStatus?>();
        foreach (var from in Enum.GetValues<RecipeStatus>())
        {
            foreach (var action in allowed.Keys.Select(key => key.Item2))
            {
                data.Add(from, action, allowed.TryGetValue((from, action), out var to) ? to : null);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Transitions))]
    public void Status_only_changes_in_the_allowed_order(RecipeStatus from, string action, RecipeStatus? expected)
    {
        var recipe = RecipeIn(from);

        var result = Run(recipe, action);

        if (expected is null)
        {
            result.ShouldFail("recipe.status.invalid");
        }
        else
        {
            result.ShouldSucceed();
        }

        Assert.Equal(expected ?? from, recipe.Status);
    }

    [Fact]
    public void A_recipe_without_ingredients_or_steps_stays_a_draft()
    {
        var withoutSteps = NewRecipe();
        withoutSteps.AddIngredient(Samples.Ingredient()).ShouldSucceed();
        var withoutIngredients = NewRecipe();
        withoutIngredients.AddStep("Mix.").ShouldSucceed();

        withoutSteps.Submit().ShouldFail("recipe.incomplete");
        withoutIngredients.Submit().ShouldFail("recipe.incomplete");

        Assert.Equal(RecipeStatus.Draft, withoutSteps.Status);
        Assert.Equal(RecipeStatus.Draft, withoutIngredients.Status);
    }

    [Theory]
    [InlineData(RecipeStatus.Pending)]
    [InlineData(RecipeStatus.Published)]
    [InlineData(RecipeStatus.Rejected)]
    [InlineData(RecipeStatus.Archived)]
    public void Only_a_draft_can_be_changed(RecipeStatus status)
    {
        var recipe = RecipeIn(status);

        recipe.AddStep("Another step.").ShouldFail("recipe.not_draft");
        recipe.AddIngredient(Samples.Ingredient()).ShouldFail("recipe.not_draft");

        Assert.Single(recipe.Steps);
        Assert.Single(recipe.Ingredients);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Alcohol_is_kept_as_informed(bool containsAlcohol) =>
        Assert.Equal(
            containsAlcohol,
            Recipe.Create(Samples.Dish(), "Sample", 1, 10, Difficulty.Easy, containsAlcohol)
                .ShouldSucceed().ContainsAlcohol);

    [Theory]
    [InlineData(0, 10, "recipe.servings.invalid")]
    [InlineData(-1, 10, "recipe.servings.invalid")]
    [InlineData(1, 0, "recipe.minutes.invalid")]
    [InlineData(1, -1, "recipe.minutes.invalid")]
    public void Servings_and_minutes_are_positive(int servings, int minutes, string code) =>
        Recipe.Create(Samples.Dish(), "Sample", servings, minutes, Difficulty.Easy, false).ShouldFail(code);

    [Fact]
    public void Texts_are_checked()
    {
        Create(" ", null).ShouldFail("recipe.name.required");
        Create(new string('a', Recipe.MaxNameLength + 1), null).ShouldFail("recipe.name.too_long");
        Create("Sample", new string('a', Recipe.MaxDescriptionLength + 1)).ShouldFail("recipe.description.too_long");

        static Result<Recipe> Create(string name, string? description) =>
            Recipe.Create(Samples.Dish(), name, 1, 10, Difficulty.Easy, false, description);
    }

    [Fact]
    public void A_recipe_has_up_to_30_steps_in_order()
    {
        var recipe = NewRecipe();
        for (var i = 1; i <= 30; i++)
        {
            recipe.AddStep($"Step {i}").ShouldSucceed();
        }

        recipe.AddStep("Step 31").ShouldFail("recipe.too_many_steps");

        Assert.Equal(Enumerable.Range(1, 30), recipe.Steps.Select(step => step.Position));
    }

    [Fact]
    public void Steps_are_checked()
    {
        var recipe = NewRecipe();

        recipe.AddStep(" ").ShouldFail("recipe_step.text.required");
        recipe.AddStep(new string('a', RecipeStep.MaxTextLength + 1)).ShouldFail("recipe_step.text.too_long");
        recipe.AddStep("Boil.", timerSeconds: 0).ShouldFail("recipe_step.timer.invalid");
        Assert.Equal(60, recipe.AddStep("Boil.", timerSeconds: 60).ShouldSucceed().TimerSeconds);
    }

    [Fact]
    public void Quantity_is_positive_or_empty()
    {
        var recipe = NewRecipe();

        recipe.AddIngredient(Samples.Ingredient(), 0).ShouldFail("recipe_ingredient.quantity.invalid");
        recipe.AddIngredient(Samples.Ingredient(), -1).ShouldFail("recipe_ingredient.quantity.invalid");
        recipe.AddIngredient(Samples.Ingredient(), 0.0004m).ShouldFail("recipe_ingredient.quantity.invalid");
        recipe.AddIngredient(Samples.Ingredient(), 1_000_000).ShouldFail("recipe_ingredient.quantity.invalid");
        Assert.Null(recipe.AddIngredient(Samples.Ingredient()).ShouldSucceed().Quantity);
        Assert.Equal(0.5m, recipe.AddIngredient(Samples.Ingredient(), 0.5m, Unit.Cup).ShouldSucceed().Quantity);

        Assert.Equal([1, 2], recipe.Ingredients.Select(ingredient => ingredient.Position));
    }

    [Fact]
    public void A_unit_needs_a_quantity() =>
        NewRecipe().AddIngredient(Samples.Ingredient(), quantity: null, Unit.Gram)
            .ShouldFail("recipe_ingredient.unit_without_quantity");

    [Fact]
    public void Ingredient_texts_have_a_limit()
    {
        var recipe = NewRecipe();

        recipe.AddIngredient(Samples.Ingredient(), note: new string('a', RecipeIngredient.MaxNoteLength + 1))
            .ShouldFail("recipe_ingredient.note.too_long");
        recipe.AddIngredient(
                Samples.Ingredient(), substitute: new string('a', RecipeIngredient.MaxSubstituteLength + 1))
            .ShouldFail("recipe_ingredient.substitute.too_long");
    }

    private static Recipe NewRecipe() =>
        Recipe.Create(Samples.Dish(), "Sample", 1, 10, Difficulty.Easy, containsAlcohol: false).ShouldSucceed();

    private static Recipe RecipeIn(RecipeStatus status)
    {
        var recipe = NewRecipe();
        recipe.AddIngredient(Samples.Ingredient()).ShouldSucceed();
        recipe.AddStep("Mix.").ShouldSucceed();

        string[] path = status switch
        {
            RecipeStatus.Draft => [],
            RecipeStatus.Pending => [nameof(Recipe.Submit)],
            RecipeStatus.Published => [nameof(Recipe.Submit), nameof(Recipe.Publish)],
            RecipeStatus.Rejected => [nameof(Recipe.Submit), nameof(Recipe.Reject)],
            RecipeStatus.Archived => [nameof(Recipe.Submit), nameof(Recipe.Publish), nameof(Recipe.Archive)],
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };
        foreach (var action in path)
        {
            Run(recipe, action).ShouldSucceed();
        }

        return recipe;
    }

    private static Result<RecipeStatus> Run(Recipe recipe, string action) => action switch
    {
        nameof(Recipe.Submit) => recipe.Submit(),
        nameof(Recipe.Publish) => recipe.Publish(),
        nameof(Recipe.Reject) => recipe.Reject(),
        nameof(Recipe.Archive) => recipe.Archive(),
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };
}
