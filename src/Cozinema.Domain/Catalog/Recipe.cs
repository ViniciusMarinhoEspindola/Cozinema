namespace Cozinema.Domain.Catalog;

/// <summary>
/// One way to prepare a dish. Only <see cref="RecipeStatus.Published"/> is public. What is public only changes
/// through a revision: a separate draft that is published or discarded.
/// </summary>
public sealed class Recipe
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 300;
    public const int MaxSteps = 30;
    public const int MaxIngredients = 100;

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
        bool containsAlcohol,
        DateTimeOffset editedAt)
    {
        Id = id;
        DishId = dishId;
        Name = name;
        Description = description;
        Servings = servings;
        Minutes = minutes;
        Difficulty = difficulty;
        ContainsAlcohol = containsAlcohol;
        EditedAt = editedAt;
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

    /// <summary>When someone last changed the content.</summary>
    public DateTimeOffset EditedAt { get; private set; }

    /// <summary>The recipe on the site that this draft will replace. Null for a recipe of its own.</summary>
    public Guid? RevisionOfId { get; private set; }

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
        DateTimeOffset editedAt,
        string? description = null,
        IReadOnlyList<IngredientLine>? ingredients = null,
        IReadOnlyList<StepLine>? steps = null)
    {
        if (Check(name, servings, minutes, difficulty, description, ingredients, steps) is { } error)
        {
            return error;
        }

        var recipe = new Recipe(
            Guid.CreateVersion7(),
            dish.Id,
            name.Trim(),
            Text.Clean(description),
            servings,
            minutes,
            difficulty,
            containsAlcohol,
            editedAt.ToUniversalTime());
        recipe.ReplaceLines(ingredients ?? [], steps ?? []);
        return recipe;
    }

    /// <inheritdoc cref="IngredientLine.Create"/>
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

        if (_ingredients.Count == MaxIngredients)
        {
            return TooManyIngredients();
        }

        var line = IngredientLine.Create(ingredient, quantity, unit, note, substitute);
        if (!line.IsSuccess)
        {
            return line.Error;
        }

        Append(line.Value);
        return _ingredients[^1];
    }

    public Result<RecipeStep> AddStep(string text, int? timerSeconds = null)
    {
        if (Status != RecipeStatus.Draft)
        {
            return NotDraft();
        }

        if (_steps.Count == MaxSteps)
        {
            return TooManySteps();
        }

        var line = StepLine.Create(text, timerSeconds);
        if (!line.IsSuccess)
        {
            return line.Error;
        }

        Append(line.Value);
        return _steps[^1];
    }

    /// <summary>Replaces the whole content of a draft, which may still be incomplete.</summary>
    public Result<Recipe> Change(
        string name,
        int servings,
        int minutes,
        Difficulty difficulty,
        bool containsAlcohol,
        string? description,
        IReadOnlyList<IngredientLine> ingredients,
        IReadOnlyList<StepLine> steps,
        DateTimeOffset editedAt)
    {
        if (Status != RecipeStatus.Draft)
        {
            return NotDraft();
        }

        if (Check(name, servings, minutes, difficulty, description, ingredients, steps) is { } error)
        {
            return error;
        }

        Name = name.Trim();
        Description = Text.Clean(description);
        Servings = servings;
        Minutes = minutes;
        Difficulty = difficulty;
        ContainsAlcohol = containsAlcohol;
        ReplaceLines(ingredients, steps);

        // The database only stores UTC.
        EditedAt = editedAt.ToUniversalTime();
        return this;
    }

    /// <summary>A draft with a copy of what is on the site, which does not change meanwhile.</summary>
    public Result<Recipe> StartRevision(DateTimeOffset editedAt)
    {
        if (Status != RecipeStatus.Published)
        {
            return new DomainError("recipe.status.invalid", "Only a published recipe has a revision.");
        }

        var revision = new Recipe(
            Guid.CreateVersion7(),
            DishId,
            Name,
            Description,
            Servings,
            Minutes,
            Difficulty,
            ContainsAlcohol,
            editedAt.ToUniversalTime())
        {
            RevisionOfId = Id,
        };
        revision.CopyLines(this);
        return revision;
    }

    /// <summary>Puts the content of the revision on the site. The id stays the same, so links keep working.</summary>
    public Result<RecipeStatus> PublishRevision(Recipe revision)
    {
        if (revision.RevisionOfId != Id)
        {
            throw new ArgumentException("The revision belongs to another recipe.", nameof(revision));
        }

        if (Status != RecipeStatus.Published)
        {
            return new DomainError("recipe.status.invalid", "Only a published recipe has a revision.");
        }

        if (revision.CheckComplete() is { } error)
        {
            return error;
        }

        Name = revision.Name;
        Description = revision.Description;
        Servings = revision.Servings;
        Minutes = revision.Minutes;
        Difficulty = revision.Difficulty;
        ContainsAlcohol = revision.ContainsAlcohol;
        EditedAt = revision.EditedAt;
        CopyLines(revision);
        return Status;
    }

    public Result<RecipeStatus> Submit()
    {
        if (RevisionOfId is not null)
        {
            return new DomainError("recipe.status.invalid", "A revision is published through its recipe.");
        }

        return Status == RecipeStatus.Draft && CheckComplete() is { } error
            ? error
            : Move(RecipeStatus.Draft, RecipeStatus.Pending);
    }

    public Result<RecipeStatus> Publish() => Move(RecipeStatus.Pending, RecipeStatus.Published);

    public Result<RecipeStatus> Reject() => Move(RecipeStatus.Pending, RecipeStatus.Rejected);

    /// <param name="hasRevision">True while there are changes that nobody published or discarded.</param>
    public Result<RecipeStatus> Archive(bool hasRevision) =>
        Status == RecipeStatus.Published && hasRevision
            ? new DomainError("recipe.revision.open", "Publish or discard the changes before archiving.")
            : Move(RecipeStatus.Published, RecipeStatus.Archived);

    private static DomainError? Check(
        string name,
        int servings,
        int minutes,
        Difficulty difficulty,
        string? description,
        IReadOnlyList<IngredientLine>? ingredients,
        IReadOnlyList<StepLine>? steps) =>
        Text.CheckRequired(name, MaxNameLength, "recipe.name")
        ?? Text.CheckOptional(description, MaxDescriptionLength, "recipe.description")
        ?? (servings < 1 ? new DomainError("recipe.servings.invalid", "A recipe serves at least one.") : null)
        ?? (minutes < 1 ? new DomainError("recipe.minutes.invalid", "A recipe takes at least one minute.") : null)
        ?? Text.CheckEnum(difficulty, "recipe.difficulty")
        ?? (ingredients?.Count > MaxIngredients ? TooManyIngredients() : null)
        ?? (steps?.Count > MaxSteps ? TooManySteps() : null);

    private static DomainError NotDraft() => new("recipe.status.not_draft", "Only a draft can be changed.");

    private static DomainError TooManyIngredients() =>
        new("recipe.ingredients.too_many", $"A recipe has up to {MaxIngredients} ingredients.");

    private static DomainError TooManySteps() =>
        new("recipe.steps.too_many", $"A recipe has up to {MaxSteps} steps.");

    private DomainError? CheckComplete() =>
        _ingredients.Count == 0
            ? new DomainError("recipe.ingredients.required", "A recipe needs at least one ingredient.")
        : _steps.Count == 0
            ? new DomainError("recipe.steps.required", "A recipe needs at least one step.")
        : null;

    private Result<RecipeStatus> Move(RecipeStatus from, RecipeStatus to)
    {
        if (Status != from)
        {
            return new DomainError("recipe.status.invalid", $"A recipe goes to {to} only from {from}.");
        }

        Status = to;
        return Status;
    }

    private void Append(IngredientLine line) =>
        _ingredients.Add(new RecipeIngredient(
            Id, _ingredients.Count + 1, line.IngredientId, line.Quantity, line.Unit, line.Note, line.Substitute));

    private void Append(StepLine line) =>
        _steps.Add(new RecipeStep(Id, _steps.Count + 1, line.Text, line.TimerSeconds));

    private void CopyLines(Recipe source) =>
        ReplaceLines(
            [.. source._ingredients.OrderBy(item => item.Position).Select(IngredientLine.From)],
            [.. source._steps.OrderBy(step => step.Position).Select(StepLine.From)]);

    // A line is identified by its position, so the ones that exist are filled in again instead of replaced.
    private void ReplaceLines(IReadOnlyList<IngredientLine> ingredients, IReadOnlyList<StepLine> steps)
    {
        _ingredients.RemoveAll(item => item.Position > ingredients.Count);
        _ingredients.ForEach(item => item.Set(ingredients[item.Position - 1]));
        foreach (var line in ingredients.Skip(_ingredients.Count))
        {
            Append(line);
        }

        _steps.RemoveAll(step => step.Position > steps.Count);
        _steps.ForEach(step => step.Set(steps[step.Position - 1]));
        foreach (var line in steps.Skip(_steps.Count))
        {
            Append(line);
        }
    }
}
