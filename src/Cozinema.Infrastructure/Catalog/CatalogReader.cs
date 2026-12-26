using Cozinema.Application.Catalog;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Catalog;

internal sealed class CatalogReader(CozinemaDbContext context) : ICatalogReader
{
    public async Task<TitleDetails?> FindTitleAsync(
        Slug slug, PageRequest page, CancellationToken cancellationToken)
    {
        var title = await context.Titles.AsNoTracking()
            .Where(title => title.Slug == slug)
            .Select(title => new
            {
                title.Id,
                title.Slug,
                title.Name,
                title.OriginalName,
                title.Type,
                title.IsAnime,
                title.Year,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (title is null)
        {
            return null;
        }

        var dishes = VisibleDishes.Get(context)
            .Where(dish => dish.Appearances.Any(appearance => appearance.TitleId == title.Id));
        var total = await dishes.CountAsync(cancellationToken);
        if (total == 0)
        {
            return null;
        }

        var items = await dishes
            .OrderBy(dish => EF.Functions.Collate(dish.Name, Collations.Portuguese)).ThenBy(dish => dish.Slug)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(dish => new DishSummary(dish.Slug.Value, dish.Name, dish.Category, dish.Illustration.Value))
            .ToListAsync(cancellationToken);

        return new TitleDetails(
            title.Slug.Value,
            title.Name,
            title.OriginalName,
            title.Type,
            title.IsAnime,
            title.Year,
            new PagedList<DishSummary>(items, page.Page, page.PageSize, total));
    }

    public async Task<DishDetails?> FindDishAsync(Slug slug, CancellationToken cancellationToken)
    {
        var dish = await VisibleDishes.Get(context)
            .Where(dish => dish.Slug == slug)
            .Select(dish => new { dish.Id, dish.Slug, dish.Name, dish.Category, dish.Illustration })
            .SingleOrDefaultAsync(cancellationToken);
        if (dish is null)
        {
            return null;
        }

        var appearances = await (
            from appearance in context.Set<Appearance>().AsNoTracking()
            where appearance.DishId == dish.Id
            join title in context.Titles on appearance.TitleId equals title.Id
            join episode in context.Set<Episode>() on appearance.EpisodeId equals episode.Id into episodes
            from episode in episodes.DefaultIfEmpty()
            orderby EF.Functions.Collate(title.Name, Collations.Portuguese), episode.Season, episode.Number, appearance.Id
            select new AppearanceDetails(
                new TitleSummary(title.Slug.Value, title.Name, title.Type, title.IsAnime, title.Year),
                episode == null ? null : episode.Season,
                episode == null ? null : episode.Number,
                appearance.Scene,
                appearance.MediaVersion,
                appearance.TimingStatus == TimingStatus.Verified ? appearance.StartsAtSeconds : null))
            .ToListAsync(cancellationToken);

        var recipes = await context.Recipes.AsNoTracking()
            .Where(recipe => recipe.DishId == dish.Id && recipe.Status == RecipeStatus.Published)
            .OrderBy(recipe => recipe.Id)
            .Select(recipe => new RecipeSummary(
                recipe.Id,
                recipe.Name,
                recipe.Description,
                recipe.Servings,
                recipe.Minutes,
                recipe.Difficulty,
                recipe.Steps.Count,
                recipe.ContainsAlcohol))
            .ToListAsync(cancellationToken);

        return new DishDetails(
            dish.Slug.Value, dish.Name, dish.Category, dish.Illustration.Value, appearances, recipes);
    }

    public async Task<PublishedRecipe?> FindRecipeAsync(Guid id, CancellationToken cancellationToken)
    {
        var found = await (
            from recipe in context.Recipes.AsNoTracking()
            where recipe.Id == id && recipe.Status == RecipeStatus.Published
            join dish in VisibleDishes.Get(context) on recipe.DishId equals dish.Id
            select new
            {
                recipe.Name,
                recipe.Description,
                recipe.Servings,
                recipe.Minutes,
                recipe.Difficulty,
                recipe.ContainsAlcohol,
                Dish = new DishSummary(dish.Slug.Value, dish.Name, dish.Category, dish.Illustration.Value),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var ingredients = await (
            from item in context.Set<RecipeIngredient>().AsNoTracking()
            where item.RecipeId == id
            join ingredient in context.Ingredients on item.IngredientId equals ingredient.Id
            orderby item.Position
            select new PublishedIngredient(
                new RecipeIngredientDetails(
                    ingredient.Name, item.Quantity, item.Unit, item.Note, item.Substitute),
                new IngredientAllergens(ingredient.Allergens, ingredient.AllergensReviewed)))
            .ToListAsync(cancellationToken);

        var steps = await context.Set<RecipeStep>().AsNoTracking()
            .Where(step => step.RecipeId == id)
            .OrderBy(step => step.Position)
            .Select(step => new RecipeStepDetails(step.Text, step.TimerSeconds))
            .ToListAsync(cancellationToken);

        return new PublishedRecipe(
            id,
            found.Name,
            found.Description,
            found.Dish,
            found.Servings,
            found.Minutes,
            found.Difficulty,
            found.ContainsAlcohol,
            ingredients,
            steps);
    }
}
