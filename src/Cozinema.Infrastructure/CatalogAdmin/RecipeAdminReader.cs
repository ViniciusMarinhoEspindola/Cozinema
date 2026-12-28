using Cozinema.Application.Catalog;
using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Recipes;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class RecipeAdminReader(CozinemaDbContext context) : IRecipeAdminReader
{
    public Task<PagedList<AdminRecipeItem>> ListAsync(
        ListRequest request, bool? hasDraft, CancellationToken cancellationToken)
    {
        var recipes =
            from recipe in context.Recipes.AsNoTracking()
            where recipe.RevisionOfId == null
            join dish in context.Dishes on recipe.DishId equals dish.Id
            select new
            {
                Recipe = recipe,
                Dish = dish,
                DraftEditedAt = recipe.Status == RecipeStatus.Draft
                    ? recipe.EditedAt
                    : context.Recipes.Where(revision => revision.RevisionOfId == recipe.Id)
                        .Select(revision => (DateTimeOffset?)revision.EditedAt).SingleOrDefault(),
            };

        if (request.Text?.Trim() is { Length: > 0 } text)
        {
            recipes = recipes.Where(item =>
                EF.Functions.Like(
                    SearchFunctions.Normalize(item.Recipe.Name), SearchFunctions.Pattern(text), "\\")
                || EF.Functions.Like(
                    EF.Property<string>(item.Dish, "SearchName"), SearchFunctions.Pattern(text), "\\"));
        }

        if (hasDraft is { } wanted)
        {
            recipes = recipes.Where(item => item.DraftEditedAt != null == wanted);
        }

        var ordered = hasDraft == true
            ? recipes.OrderBy(item => item.DraftEditedAt)
            : recipes.OrderBy(item => EF.Functions.Collate(item.Dish.Name, Collations.Portuguese))
                .ThenBy(item => EF.Functions.Collate(item.Recipe.Name, Collations.Portuguese));
        return ordered.ThenBy(item => item.Recipe.Id)
            .Select(item => new AdminRecipeItem(
                item.Recipe.Id, item.Recipe.Name, item.Dish.Name, item.Recipe.Status, item.DraftEditedAt))
            .ToPageAsync(request, cancellationToken);
    }

    public async Task<AdminRecipe?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        // The versions come first. If someone saves between the queries, the next edit is refused as outdated.
        var rows = await context.Recipes.AsNoTracking()
            .Where(recipe => recipe.Id == id || recipe.RevisionOfId == id)
            .Select(recipe => new Row(recipe, EF.Property<uint>(recipe, RowVersion.Property)))
            .ToListAsync(cancellationToken);
        if (rows.SingleOrDefault(row => row.Recipe.Id == id && row.Recipe.RevisionOfId is null) is not { } main)
        {
            return null;
        }

        var dish = await context.Dishes.AsNoTracking()
            .Where(dish => dish.Id == main.Recipe.DishId)
            .Select(dish => new AdminRecipeDish(dish.Id, dish.Name, dish.Appearances.Any()))
            .SingleAsync(cancellationToken);
        var isDraft = main.Recipe.Status == RecipeStatus.Draft;
        var draft = isDraft ? main : rows.SingleOrDefault(row => row.Recipe.RevisionOfId == id);
        return new AdminRecipe(
            id,
            main.Version,
            main.Recipe.Status,
            dish,
            isDraft ? null : await GetContentAsync(main.Recipe, cancellationToken),
            draft is null
                ? null
                : new AdminRecipeDraft(
                    draft.Version, draft.Recipe.EditedAt, await GetContentAsync(draft.Recipe, cancellationToken)));
    }

    private async Task<AdminRecipeContent> GetContentAsync(Recipe recipe, CancellationToken cancellationToken)
    {
        var ingredients = await (
            from item in context.Set<RecipeIngredient>().AsNoTracking()
            where item.RecipeId == recipe.Id
            join ingredient in context.Ingredients on item.IngredientId equals ingredient.Id
            orderby item.Position
            select new
            {
                Details = new AdminRecipeIngredient(
                    ingredient.Id, ingredient.Name, item.Quantity, item.Unit, item.Note, item.Substitute),
                Allergens = new IngredientAllergens(ingredient.Allergens, ingredient.AllergensReviewed),
            })
            .ToListAsync(cancellationToken);
        var steps = await context.Set<RecipeStep>().AsNoTracking()
            .Where(step => step.RecipeId == recipe.Id)
            .OrderBy(step => step.Position)
            .Select(step => new RecipeStepDetails(step.Text, step.TimerSeconds))
            .ToListAsync(cancellationToken);

        return new AdminRecipeContent(
            recipe.Name,
            recipe.Description,
            recipe.Servings,
            recipe.Minutes,
            recipe.Difficulty,
            recipe.ContainsAlcohol,
            RecipeAllergens.From(ingredients.Select(ingredient => ingredient.Allergens)),
            [.. ingredients.Select(ingredient => ingredient.Details)],
            steps);
    }

    private sealed record Row(Recipe Recipe, uint Version);
}
