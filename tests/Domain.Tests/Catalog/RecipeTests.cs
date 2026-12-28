using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class RecipeTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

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

        withoutSteps.Submit().ShouldFail("recipe.steps.required");
        withoutIngredients.Submit().ShouldFail("recipe.ingredients.required");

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

        recipe.AddStep("Another step.").ShouldFail("recipe.status.not_draft");
        recipe.AddIngredient(Samples.Ingredient()).ShouldFail("recipe.status.not_draft");

        Change(recipe, "Another", [], []).ShouldFail("recipe.status.not_draft");

        Assert.Equal("Sample", recipe.Name);
        Assert.Single(recipe.Steps);
        Assert.Single(recipe.Ingredients);
    }

    [Fact]
    public void Changing_a_draft_replaces_everything_and_it_may_be_incomplete()
    {
        var recipe = NewRecipe();
        Change(recipe, "First", ["note a", "note b", "note c"], ["Mix."]).ShouldSucceed();
        Assert.Equal(["note a", "note b", "note c"], NotesOf(recipe));

        Change(recipe, " Second ", ["note d"], ["Cut.", "Boil."]).ShouldSucceed();
        Assert.Equal(
            ("Second", "Text", 4, 50, Difficulty.Hard, true, Now.AddDays(1)),
            (recipe.Name, recipe.Description, recipe.Servings, recipe.Minutes, recipe.Difficulty,
                recipe.ContainsAlcohol, recipe.EditedAt));
        Assert.Equal(["note d"], NotesOf(recipe));
        Assert.Equal([(1, "Cut."), (2, "Boil.")], recipe.Steps.Select(step => (step.Position, step.Text)));

        Change(recipe, "Third", [], []).ShouldSucceed();
        Assert.Empty(recipe.Ingredients);
        Assert.Empty(recipe.Steps);
    }

    [Fact]
    public void A_refused_change_keeps_the_draft_as_it_was()
    {
        var recipe = NewRecipe();

        Change(recipe, " ", [], []).ShouldFail("recipe.name.required");
        Change(recipe, "New", [.. Enumerable.Repeat("a", 101)], []).ShouldFail("recipe.ingredients.too_many");
        Change(recipe, "New", [], [.. Enumerable.Repeat("a", 31)]).ShouldFail("recipe.steps.too_many");

        Assert.Equal(("Sample", Now), (recipe.Name, recipe.EditedAt));
    }

    [Fact]
    public void A_revision_changes_the_recipe_only_when_it_is_published()
    {
        var recipe = RecipeIn(RecipeStatus.Published);
        var id = recipe.Id;

        var revision = recipe.StartRevision(Now.AddHours(1)).ShouldSucceed();
        Assert.Equal(
            (id, recipe.DishId, "Sample", RecipeStatus.Draft, Now.AddHours(1)),
            (revision.RevisionOfId, revision.DishId, revision.Name, revision.Status, revision.EditedAt));
        Assert.Equal("Mix.", Assert.Single(revision.Steps).Text);
        Assert.Equal(recipe.Ingredients.Single().IngredientId, Assert.Single(revision.Ingredients).IngredientId);

        Change(revision, "Better", ["note"], ["Cut.", "Boil."]).ShouldSucceed();
        Assert.Equal(("Sample", 1), (recipe.Name, recipe.Steps.Count));

        recipe.PublishRevision(revision).ShouldSucceed();
        Assert.Equal((id, "Better", RecipeStatus.Published), (recipe.Id, recipe.Name, recipe.Status));
        Assert.Equal(["note"], NotesOf(recipe));
        Assert.Equal(["Cut.", "Boil."], recipe.Steps.Select(step => step.Text));
        Assert.All(recipe.Steps, step => Assert.Equal(id, step.RecipeId));
    }

    [Fact]
    public void An_incomplete_revision_is_not_published()
    {
        var recipe = RecipeIn(RecipeStatus.Published);
        var revision = recipe.StartRevision(Now).ShouldSucceed();

        Change(revision, "Better", [], ["Cut."]).ShouldSucceed();
        recipe.PublishRevision(revision).ShouldFail("recipe.ingredients.required");
        Change(revision, "Better", ["note"], []).ShouldSucceed();
        recipe.PublishRevision(revision).ShouldFail("recipe.steps.required");

        Assert.Equal("Sample", recipe.Name);
    }

    [Fact]
    public void A_revision_never_goes_live_by_itself()
    {
        var recipe = RecipeIn(RecipeStatus.Published);
        var revision = recipe.StartRevision(Now).ShouldSucceed();

        revision.Submit().ShouldFail("recipe.status.invalid");
        revision.StartRevision(Now).ShouldFail("recipe.status.invalid");
        Assert.Throws<ArgumentException>(() => RecipeIn(RecipeStatus.Published).PublishRevision(revision));
    }

    [Theory]
    [InlineData(RecipeStatus.Draft)]
    [InlineData(RecipeStatus.Pending)]
    [InlineData(RecipeStatus.Rejected)]
    [InlineData(RecipeStatus.Archived)]
    public void Only_a_published_recipe_has_a_revision(RecipeStatus status) =>
        RecipeIn(status).StartRevision(Now).ShouldFail("recipe.status.invalid");

    [Fact]
    public void A_recipe_with_an_open_revision_is_not_archived()
    {
        var recipe = RecipeIn(RecipeStatus.Published);

        recipe.Archive(hasRevision: true).ShouldFail("recipe.revision.open");

        Assert.Equal(RecipeStatus.Published, recipe.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Alcohol_is_kept_as_informed(bool containsAlcohol) =>
        Assert.Equal(
            containsAlcohol,
            Recipe.Create(Samples.Dish(), "Sample", 1, 10, Difficulty.Easy, containsAlcohol, Now)
                .ShouldSucceed().ContainsAlcohol);

    [Theory]
    [InlineData(0, 10, "recipe.servings.invalid")]
    [InlineData(-1, 10, "recipe.servings.invalid")]
    [InlineData(1, 0, "recipe.minutes.invalid")]
    [InlineData(1, -1, "recipe.minutes.invalid")]
    public void Servings_and_minutes_are_positive(int servings, int minutes, string code) =>
        Recipe.Create(Samples.Dish(), "Sample", servings, minutes, Difficulty.Easy, false, Now).ShouldFail(code);

    [Fact]
    public void Texts_are_checked()
    {
        Create(" ", null).ShouldFail("recipe.name.required");
        Create(new string('a', Recipe.MaxNameLength + 1), null).ShouldFail("recipe.name.too_long");
        Create("Sample", new string('a', Recipe.MaxDescriptionLength + 1)).ShouldFail("recipe.description.too_long");

        static Result<Recipe> Create(string name, string? description) =>
            Recipe.Create(Samples.Dish(), name, 1, 10, Difficulty.Easy, false, Now, description);
    }

    [Fact]
    public void A_recipe_has_up_to_30_steps_in_order()
    {
        var recipe = NewRecipe();
        for (var i = 1; i <= 30; i++)
        {
            recipe.AddStep($"Step {i}").ShouldSucceed();
        }

        recipe.AddStep("Step 31").ShouldFail("recipe.steps.too_many");

        Assert.Equal(Enumerable.Range(1, 30), recipe.Steps.Select(step => step.Position));
    }

    [Fact]
    public void Steps_are_checked()
    {
        var recipe = NewRecipe();

        recipe.AddStep(" ").ShouldFail("recipe_step.text.required");
        recipe.AddStep(new string('a', RecipeStep.MaxTextLength + 1)).ShouldFail("recipe_step.text.too_long");
        recipe.AddStep("Boil.", timerSeconds: 0).ShouldFail("recipe_step.timer_seconds.invalid");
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
            .ShouldFail("recipe_ingredient.unit.without_quantity");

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

    [Fact]
    public void Values_out_of_the_lists_are_refused()
    {
        Recipe.Create(Samples.Dish(), "Sample", 1, 10, (Difficulty)99, false, Now)
            .ShouldFail("recipe.difficulty.invalid");
        IngredientLine.Create(Samples.Ingredient(), 1, (Unit)99).ShouldFail("recipe_ingredient.unit.invalid");
    }

    private static Result<Recipe> Change(Recipe recipe, string name, string[] notes, string[] steps) =>
        recipe.Change(
            name,
            4,
            50,
            Difficulty.Hard,
            containsAlcohol: true,
            " Text ",
            [.. notes.Select(note => IngredientLine.Create(Samples.Ingredient(), note: note).ShouldSucceed())],
            [.. steps.Select(step => StepLine.Create(step).ShouldSucceed())],
            Now.AddDays(1));

    private static IEnumerable<string?> NotesOf(Recipe recipe) => recipe.Ingredients.Select(item => item.Note);

    private static Recipe NewRecipe() =>
        Recipe.Create(Samples.Dish(), "Sample", 1, 10, Difficulty.Easy, containsAlcohol: false, Now).ShouldSucceed();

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
        nameof(Recipe.Archive) => recipe.Archive(hasRevision: false),
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };
}
