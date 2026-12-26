using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.Catalog;

public sealed class GetDishHandler(ICatalogReader reader)
{
    public async Task<Result<DishDetails>> HandleAsync(string slug, CancellationToken cancellationToken)
    {
        var valid = Slug.Create(slug);
        var dish = valid.IsSuccess ? await reader.FindDishAsync(valid.Value, cancellationToken) : null;
        return dish is null ? Errors.NotFound : dish;
    }
}
