using Cozinema.Application.CatalogAdmin.Ingredients;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class IngredientRepository(CozinemaDbContext context) : IIngredientRepository
{
    public async Task<Result<Ingredient>> FindAsync(Guid id, uint version, CancellationToken cancellationToken) =>
        context.Expect(
            await context.Ingredients.SingleOrDefaultAsync(ingredient => ingredient.Id == id, cancellationToken),
            version);

    public void Add(Ingredient ingredient) => context.Ingredients.Add(ingredient);

    public void Remove(Ingredient ingredient) => context.Ingredients.Remove(ingredient);

    public Task<DomainError?> SaveAsync(CancellationToken cancellationToken) =>
        context.TrySaveAsync(cancellationToken);
}
