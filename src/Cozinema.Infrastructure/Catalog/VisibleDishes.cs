using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Catalog;

internal static class VisibleDishes
{
    /// <summary>The only way public queries reach a dish: with a published recipe and at least one scene.</summary>
    public static IQueryable<Dish> Get(CozinemaDbContext context) =>
        context.Dishes.AsNoTracking().Where(dish =>
            dish.Appearances.Any()
            && context.Recipes.Any(recipe => recipe.DishId == dish.Id && recipe.Status == RecipeStatus.Published));
}
