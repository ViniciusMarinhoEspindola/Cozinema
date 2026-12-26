using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using FluentValidation;

namespace Cozinema.Application.Catalog;

public sealed class GetTitleHandler(ICatalogReader reader, IValidator<PageRequest> validator)
{
    public async Task<Result<TitleDetails>> HandleAsync(
        string slug, PageRequest page, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(page);
        if (!validation.IsValid)
        {
            return InvalidRequest.From(validation);
        }

        var valid = Slug.Create(slug);
        var title = valid.IsSuccess ? await reader.FindTitleAsync(valid.Value, page, cancellationToken) : null;
        return title is null ? Errors.NotFound : title;
    }
}
