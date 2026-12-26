namespace Cozinema.Domain.Catalog;

/// <summary>One way to prepare a dish. Only <see cref="RecipeStatus.Published"/> is public.</summary>
public sealed class Recipe
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 300;
    public const int MaxSteps = 30;

    private readonly List<RecipeIngredient> _ingredients = [];
    private readonly List<RecipeStep> _steps = [];

    private Recipe(
        Guid id,
        Guid dishId,
        string name,
        string? description,
        int servings,
        int minutes,
        Difficulty difficulty,
        bool containsAlcohol)
    {
        Id = id;
        DishId = dishId;
        Name = name;
        Description = description;
        Servings = servings;
        Minutes = minutes;
        Difficulty = difficulty;
        ContainsAlcohol = containsAlcohol;
    }

    public Guid Id { get; private set; }

    public Guid DishId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public int Servings { get; private set; }

    public int Minutes { get; private set; }

    public Difficulty Difficulty { get; private set; }

    /// <summary>True for any main ingredient with alcohol, even when it is cooked.</summary>
    public bool ContainsAlcohol { get; private set; }

    public RecipeStatus Status { get; private set; } = RecipeStatus.Draft;

    public IReadOnlyCollection<RecipeIngredient> Ingredients => _ingredients.AsReadOnly();

    public IReadOnlyCollection<RecipeStep> Steps => _steps.AsReadOnly();

    public static Result<Recipe> Create(
        Dish dish,
        string name,
        int servings,
        int minutes,
        Difficulty difficulty,
        bool containsAlcohol,
        string? description = null)
    {
        var error = Text.CheckRequired(name, MaxNameLength, "recipe.name")
            ?? Text.CheckOptional(description, MaxDescriptionLength, "recipe.description");
        if (error is not null)
        {
            return error;
        }

        if (servings < 1)
        {
            return new DomainError("recipe.servings.invalid", "A recipe serves at least one.");
        }

        if (minutes < 1)
        {
            return new DomainError("recipe.minutes.invalid", "A recipe takes at least one minute.");
        }

        return new Recipe(
            Guid.CreateVersion7(),
            dish.Id,
            name.Trim(),
            Text.Clean(description),
            servings,
            minutes,
            difficulty,
            containsAlcohol);
    }

    /// <param name="ingredient">Ingredient from the catalog.</param>
    /// <param name="quantity">Null means "to taste".</param>
    /// <param name="unit">Null for things that are counted.</param>
    /// <param name="note">Detail such as "chopped".</param>
    /// <param name="substitute">What to use instead.</param>
    public Result<RecipeIngredient> AddIngredient(
        Ingredient ingredient,
        decimal? quantity = null,
        Unit? unit = null,
        string? note = null,
        string? substitute = null)
    {
        if (Status != RecipeStatus.Draft)
        {
            return NotDraft();
        }

        if (quantity is { } value
            && (value is <= 0 or > RecipeIngredient.MaxQuantity
                || decimal.Round(value, RecipeIngredient.QuantityDecimals) != value))
        {
            return new DomainError(
                "recipe_ingredient.quantity.invalid",
                $"The quantity is empty, or positive with up to {RecipeIngredient.QuantityDecimals} decimals.");
        }

        if (unit is not null && quantity is null)
        {
            return new DomainError("recipe_ingredient.unit_without_quantity", "A unit needs a quantity.");
        }

        var error = Text.CheckOptional(note, RecipeIngredient.MaxNoteLength, "recipe_ingredient.note")
            ?? Text.CheckOptional(
                substitute, RecipeIngredient.MaxSubstituteLength, "recipe_ingredient.substitute");
        if (error is not null)
        {
            return error;
        }

        var added = new RecipeIngredient(
            Id,
            _ingredients.Count + 1,
            ingredient.Id,
            quantity,
            unit,
            Text.Clean(note),
            Text.Clean(substitute));
        _ingredients.Add(added);
        return added;
    }

    public Result<RecipeStep> AddStep(string text, int? timerSeconds = null)
    {
        if (Status != RecipeStatus.Draft)
        {
            return NotDraft();
        }

        if (_steps.Count == MaxSteps)
        {
            return new DomainError("recipe.too_many_steps", $"A recipe has up to {MaxSteps} steps.");
        }

        if (Text.CheckRequired(text, RecipeStep.MaxTextLength, "recipe_step.text") is { } error)
        {
            return error;
        }

        if (timerSeconds < 1)
        {
            return new DomainError("recipe_step.timer.invalid", "The timer is positive or empty.");
        }

        var added = new RecipeStep(Id, _steps.Count + 1, text.Trim(), timerSeconds);
        _steps.Add(added);
        return added;
    }

    public Result<RecipeStatus> Submit()
    {
        if (Status == RecipeStatus.Draft && (_ingredients.Count == 0 || _steps.Count == 0))
        {
            return new DomainError("recipe.incomplete", "A recipe needs at least one ingredient and one step.");
        }

        return Move(RecipeStatus.Draft, RecipeStatus.Pending);
    }

    public Result<RecipeStatus> Publish() => Move(RecipeStatus.Pending, RecipeStatus.Published);

    public Result<RecipeStatus> Reject() => Move(RecipeStatus.Pending, RecipeStatus.Rejected);

    public Result<RecipeStatus> Archive() => Move(RecipeStatus.Published, RecipeStatus.Archived);

    private Result<RecipeStatus> Move(RecipeStatus from, RecipeStatus to)
    {
        if (Status != from)
        {
            return new DomainError("recipe.status.invalid", $"A recipe goes to {to} only from {from}.");
        }

        Status = to;
        return Status;
    }

    private static DomainError NotDraft() => new("recipe.not_draft", "Only a draft can be changed.");
}
