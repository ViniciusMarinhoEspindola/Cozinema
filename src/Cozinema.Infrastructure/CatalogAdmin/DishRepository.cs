using Cozinema.Application.CatalogAdmin.Dishes;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class DishRepository(CozinemaDbContext context) : IDishRepository
{
    public async Task<Dish?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await context.LockAsync($"SELECT 1 FROM dishes WHERE id = {id} FOR UPDATE", cancellationToken);
        return await context.Dishes.Include(dish => dish.Appearances)
            .SingleOrDefaultAsync(dish => dish.Id == id, cancellationToken);
    }

    public async Task<Result<Dish>> FindAsync(Guid id, uint version, CancellationToken cancellationToken) =>
        context.Expect(await FindAsync(id, cancellationToken), version);

    public async Task<Result<Dish>> FindByAppearanceAsync(
        Guid appearanceId, uint version, CancellationToken cancellationToken)
    {
        await context.LockAsync(
            $"SELECT 1 FROM dishes WHERE id = (SELECT dish_id FROM appearances WHERE id = {appearanceId}) FOR UPDATE",
            cancellationToken);
        var dish = await context.Dishes.Include(dish => dish.Appearances)
            .SingleOrDefaultAsync(
                dish => dish.Appearances.Any(appearance => appearance.Id == appearanceId), cancellationToken);
        var appearance = context.Expect(
            dish?.Appearances.Single(appearance => appearance.Id == appearanceId), version);
        return appearance.IsSuccess ? dish! : appearance.Error;
    }

    public Task<Title?> FindTitleAsync(Guid id, CancellationToken cancellationToken) =>
        context.Titles.AsNoTracking().Include(title => title.Episodes)
            .SingleOrDefaultAsync(title => title.Id == id, cancellationToken);

    public Task<bool> IsVisibleAsync(Guid id, CancellationToken cancellationToken) =>
        VisibleDishes.Get(context).AnyAsync(dish => dish.Id == id, cancellationToken);

    public void Add(Dish dish) => context.Dishes.Add(dish);

    public void Remove(Dish dish)
    {
        context.RemoveRange(dish.Appearances);
        context.Dishes.Remove(dish);
    }

    public void Remove(Appearance appearance) => context.Remove(appearance);

    public Task<DomainError?> SaveAsync(CancellationToken cancellationToken) =>
        context.TrySaveAsync(cancellationToken);
}
