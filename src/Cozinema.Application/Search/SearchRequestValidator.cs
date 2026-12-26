using Cozinema.Application.Common;
using FluentValidation;

namespace Cozinema.Application.Search;

public sealed class SearchRequestValidator : AbstractValidator<SearchRequest>
{
    public const int MaxLength = 100;
    public const int MaxWords = 8;

    public SearchRequestValidator()
    {
        Include(new PageRequestValidator());

        RuleFor(request => request.Text)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(MaxLength)
            .WithMessage($"Must have up to {MaxLength} characters.")
            .Must(text => SearchText.Parse(text).Words.Count <= MaxWords)
            .WithMessage($"Must have up to {MaxWords} words.")
            .OverridePropertyName("q");

        // A number is also read as an enum, even when no value has it.
        RuleFor(request => request.Type).IsInEnum().OverridePropertyName("type").WithMessage("Unknown value.");
        RuleFor(request => request.Category).IsInEnum().OverridePropertyName("category").WithMessage("Unknown value.");
    }
}
