using FluentValidation;

namespace Cozinema.Application.Common;

public sealed record PageRequest(int Page = 1, int PageSize = PageRequest.DefaultSize)
{
    public const int DefaultSize = 20;
    public const int MaxSize = 50;
    public const int MaxPage = 10_000;

    public int Skip => (Page - 1) * PageSize;
}

public sealed record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed class PageRequestValidator : AbstractValidator<PageRequest>
{
    public PageRequestValidator()
    {
        RuleFor(request => request.Page)
            .InclusiveBetween(1, PageRequest.MaxPage)
            .OverridePropertyName("page")
            .WithMessage($"Must be between 1 and {PageRequest.MaxPage}.");
        RuleFor(request => request.PageSize)
            .InclusiveBetween(1, PageRequest.MaxSize)
            .OverridePropertyName("pageSize")
            .WithMessage($"Must be between 1 and {PageRequest.MaxSize}.");
    }
}
