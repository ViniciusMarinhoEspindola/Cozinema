using Cozinema.Application.CatalogAdmin.Recipes;
using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class RecipeRepository(CozinemaDbContext context) : IRecipeRepository
{
    // The dish is what gets locked, because its scenes and its slug depend on whether it has a published recipe.
    public async Task<RecipeInEdit?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await context.LockAsync(
            $"SELECT 1 FROM dishes WHERE id = (SELECT dish_id FROM recipes WHERE id = {id}) FOR UPDATE",
            cancellationToken);
        var found = await context.Recipes
            .Include(recipe => recipe.Ingredients.OrderBy(item => item.Position))
            .Include(recipe => recipe.Steps.OrderBy(step => step.Position))
            .AsSplitQuery()
            .Where(recipe => recipe.Id == id || recipe.RevisionOfId == id)
            .ToListAsync(cancellationToken);
        return found.SingleOrDefault(recipe => recipe.Id == id && recipe.RevisionOfId is null) is { } recipe
            ? new RecipeInEdit(recipe, found.SingleOrDefault(other => other.RevisionOfId == id))
            : null;
    }

    public async Task<Result<RecipeInEdit>> FindAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var found = await FindAsync(id, cancellationToken);
        var recipe = context.Expect(found?.Recipe, version);
        return recipe.IsSuccess ? found! : recipe.Error;
    }

    public async Task<Result<RecipeInEdit>> FindDraftAsync(
        Guid id, uint version, CancellationToken cancellationToken)
    {
        if (await FindAsync(id, cancellationToken) is not { } found)
        {
            return Errors.NotFound;
        }

        // Without a draft, someone else published or discarded the one that the person saw.
        return found.Draft is { } draft && context.VersionOf(draft) == version ? found : Errors.EditConflict;
    }

    public Task<Dish?> FindDishAsync(Guid id, CancellationToken cancellationToken) =>
        context.Dishes.AsNoTracking().SingleOrDefaultAsync(dish => dish.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Ingredient>> FindIngredientsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await context.Ingredients.AsNoTracking()
            .Where(ingredient => EF.Parameter(ids).Contains(ingredient.Id))
            .ToDictionaryAsync(ingredient => ingredient.Id, cancellationToken);

    public void Add(Recipe recipe) => context.Recipes.Add(recipe);

    public void Remove(Recipe recipe) => context.Recipes.Remove(recipe);

    // Every edit has a new date, so the version of the recipe changes even when only a step did.
    public Task<DomainError?> SaveAsync(CancellationToken cancellationToken) =>
        context.TrySaveAsync(cancellationToken);
}
