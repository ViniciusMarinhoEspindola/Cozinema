using Cozinema.Application.Common;
using Cozinema.Domain;
using FluentValidation;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class ListDishesHandler(IDishAdminReader reader, IValidator<ListRequest> validator)
{
    public async Task<Result<PagedList<AdminDishItem>>> HandleAsync(
        ListRequest request, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        return validation.IsValid
            ? await reader.ListAsync(request, cancellationToken)
            : InvalidRequest.From(validation);
    }
}
