namespace Cozinema.Domain.Catalog;

/// <summary>What a recipe says in one step, already checked.</summary>
public sealed record StepLine
{
    private StepLine(string text, int? timerSeconds)
    {
        Text = text;
        TimerSeconds = timerSeconds;
    }

    public string Text { get; }

    public int? TimerSeconds { get; }

    public static Result<StepLine> Create(string text, int? timerSeconds = null)
    {
        if (Domain.Text.CheckRequired(text, RecipeStep.MaxTextLength, "recipe_step.text") is { } error)
        {
            return error;
        }

        return timerSeconds < 1
            ? new DomainError("recipe_step.timer_seconds.invalid", "The timer is positive or empty.")
            : new StepLine(text.Trim(), timerSeconds);
    }

    internal static StepLine From(RecipeStep step) => new(step.Text, step.TimerSeconds);
}
