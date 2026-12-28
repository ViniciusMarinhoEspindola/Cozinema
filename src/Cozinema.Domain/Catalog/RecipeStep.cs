namespace Cozinema.Domain.Catalog;

/// <summary>Created by <see cref="Recipe.AddStep"/>.</summary>
public sealed class RecipeStep
{
    public const int MaxTextLength = 1000;

    internal RecipeStep(Guid recipeId, int position, string text, int? timerSeconds)
    {
        RecipeId = recipeId;
        Position = position;
        Text = text;
        TimerSeconds = timerSeconds;
    }

    public Guid RecipeId { get; private set; }

    public int Position { get; private set; }

    public string Text { get; private set; }

    public int? TimerSeconds { get; private set; }

    internal void Set(StepLine line)
    {
        Text = line.Text;
        TimerSeconds = line.TimerSeconds;
    }
}
