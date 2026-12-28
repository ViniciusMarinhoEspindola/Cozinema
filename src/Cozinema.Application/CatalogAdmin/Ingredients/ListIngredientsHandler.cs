using Cozinema.Application.Common;
using Cozinema.Domain;
using FluentValidation;

namespace Cozinema.Application.CatalogAdmin.Ingredients;

public sealed class ListIngredientsHandler(IIngredientAdminReader reader, IValidator<ListRequest> validator)
{
    public async Task<Result<PagedList<AdminIngredient>>> HandleAsync(
        ListRequest request, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        return validation.IsValid
            ? await reader.ListAsync(request, cancellationToken)
            : InvalidRequest.From(validation);
    }
}
