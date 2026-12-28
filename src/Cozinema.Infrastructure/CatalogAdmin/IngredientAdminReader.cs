using System.Linq.Expressions;
using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Ingredients;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class IngredientAdminReader(CozinemaDbContext context) : IIngredientAdminReader
{
    private static readonly Expression<Func<Ingredient, AdminIngredient>> Details = ingredient =>
        new AdminIngredient(
            ingredient.Id,
            EF.Property<uint>(ingredient, RowVersion.Property),
            ingredient.Name,
            ingredient.Allergens,
            ingredient.AllergensReviewed);

    public Task<PagedList<AdminIngredient>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        context.Ingredients.AsNoTracking()
            .WhereContains("SearchText", request.Text)
            .OrderBy(ingredient => EF.Functions.Collate(ingredient.Name, Collations.Portuguese))
            .ThenBy(ingredient => ingredient.Id)
            .Select(Details)
            .ToPageAsync(request, cancellationToken);

    public Task<AdminIngredient?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Ingredients.AsNoTracking()
            .Where(ingredient => ingredient.Id == id)
            .Select(Details)
            .SingleOrDefaultAsync(cancellationToken);
}
