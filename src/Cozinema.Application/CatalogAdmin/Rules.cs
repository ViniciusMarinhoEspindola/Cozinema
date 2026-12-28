using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin;

/// <summary>Turns a rule of the domain that was broken into an answer for who is editing.</summary>
internal static class Rules
{
    public static DomainError ToAnswer(this DomainError broken) => broken.Code switch
    {
        "episode.duplicate" or "appearance.duplicate" => Errors.AlreadyExists,
        "episode.title_not_series" or "recipe.status.invalid" or "recipe.status.not_draft"
            or "recipe.revision.open" =>
            InvalidState(broken),
        "title.slug.locked" or "dish.slug.locked" or "title.type.has_episodes"
            or "appearance.starts_at_seconds.required" or "appearance.media_version.required"
            or "recipe.ingredients.required" or "recipe.steps.required" =>
            InvalidState(broken, FieldOf(broken)),
        _ => Invalid(FieldOf(broken), broken.Message),
    };

    /// <param name="broken">Rule that a line of a list broke.</param>
    /// <param name="line">Where the line is, such as "steps[2]".</param>
    public static InvalidRequest ToAnswer(this DomainError broken, string line) =>
        Invalid($"{line}.{FieldOf(broken)}", broken.Message);

    public static InvalidRequest Invalid(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>The text as a slug, or an error in the field.</summary>
    public static Result<Slug> ParseSlug(string text, string field)
    {
        var slug = Slug.Create(text);
        return slug.IsSuccess ? slug : Invalid(field, slug.Error.Message);
    }

    private static RefusedByState InvalidState(DomainError broken, string? field = null) =>
        new("invalid_state", broken.Message, field);

    // The codes are "item.field.rule", with the field in snake_case.
    private static string FieldOf(DomainError broken)
    {
        if (broken.Code.Split('.') is not [_, var field, _])
        {
            throw new InvalidOperationException($"No field for error '{broken.Code}'.");
        }

        var words = field.Split('_');
        return words[0] + string.Concat(words.Skip(1).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
    }
}
