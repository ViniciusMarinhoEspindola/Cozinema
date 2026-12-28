using Cozinema.Application.Common;
using FluentValidation;

namespace Cozinema.Application.CatalogAdmin;

/// <param name="Text">Part of the name. Without it, everything is listed.</param>
public sealed record ListRequest(string? Text, int Page = 1, int PageSize = PageRequest.DefaultSize)
    : PageRequest(Page, PageSize);

public sealed class ListRequestValidator : AbstractValidator<ListRequest>
{
    public const int MaxLength = 100;

    public ListRequestValidator()
    {
        Include(new PageRequestValidator());

        RuleFor(request => request.Text)
            .MaximumLength(MaxLength)
            .WithMessage($"Must have up to {MaxLength} characters.")
            .Must(text => text?.Contains('\0', StringComparison.Ordinal) != true)
            .WithMessage("Has a character that cannot be searched.")
            .OverridePropertyName("q");
    }
}
