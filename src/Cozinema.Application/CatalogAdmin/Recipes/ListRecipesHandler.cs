using Cozinema.Application.Common;
using Cozinema.Domain;
using FluentValidation;

namespace Cozinema.Application.CatalogAdmin.Recipes;

public sealed class ListRecipesHandler(IRecipeAdminReader reader, IValidator<ListRequest> validator)
{
    public async Task<Result<PagedList<AdminRecipeItem>>> HandleAsync(
        ListRequest request, bool? hasDraft, CancellationToken cancellationToken)
    {
        var validation = validator.Validate(request);
        return validation.IsValid
            ? await reader.ListAsync(request, hasDraft, cancellationToken)
            : InvalidRequest.From(validation);
    }
}
