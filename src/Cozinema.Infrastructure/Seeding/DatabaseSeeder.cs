using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Cozinema.Infrastructure.Seeding;

/// <summary>Adds what is missing. What already exists stays as it is, even when it differs from the file.</summary>
public static partial class DatabaseSeeder
{
    /// <param name="connectionString">The restricted user of the API is enough.</param>
    /// <param name="logger">Receives the result.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public static Task RunAsync(string connectionString, ILogger logger, CancellationToken cancellationToken) =>
        RunAsync(SeedData.ForDevelopment(), connectionString, logger, cancellationToken);

    internal static async Task RunAsync(
        SeedData data,
        string connectionString,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var options = new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(connectionString).Options;
        await using var context = new CozinemaDbContext(options);

        // The dish is the unit: everything else only comes with it. Otherwise a recipe or an ingredient
        // that someone renamed or removed would come back.
        var existing = await context.Dishes.Select(dish => dish.Slug).ToListAsync(cancellationToken);
        var missing = data.Dishes.Where(dish => !existing.Contains(Valid(Slug.Create(dish.Slug)))).ToList();

        var usedTitles = missing.SelectMany(dish => dish.Appearances).Select(a => a.Title).ToHashSet();
        var titles = await AddTitlesAsync(
            context, data.Titles.Where(title => usedTitles.Contains(title.Slug)), cancellationToken);

        var usedIngredients = missing.SelectMany(dish => dish.Recipes)
            .SelectMany(recipe => recipe.Ingredients).Select(i => i.Name).ToHashSet();
        var ingredients = await AddIngredientsAsync(
            context, data.Ingredients.Where(i => usedIngredients.Contains(i.Name)), cancellationToken);

        foreach (var dish in missing)
        {
            AddDish(context, dish, titles, ingredients);
        }

        // A single call, so everything is saved in one transaction.
        await context.SaveChangesAsync(cancellationToken);
        LogDone(logger, missing.Count, data.Dishes.Count - missing.Count);
    }

    private static async Task<Dictionary<string, Title>> AddTitlesAsync(
        CozinemaDbContext context, IEnumerable<SeedTitle> seeds, CancellationToken cancellationToken)
    {
        var titles = await context.Titles.Include(title => title.Episodes)
            .ToDictionaryAsync(title => title.Slug.Value, cancellationToken);

        foreach (var seed in seeds.Where(seed => !titles.ContainsKey(seed.Slug)))
        {
            var title = Valid(Title.Create(
                Valid(Slug.Create(seed.Slug)), seed.Name, seed.Type, seed.IsAnime, seed.OriginalName, seed.Year));
            context.Titles.Add(title);
            titles.Add(seed.Slug, title);
        }

        return titles;
    }

    private static async Task<Dictionary<string, Ingredient>> AddIngredientsAsync(
        CozinemaDbContext context, IEnumerable<SeedIngredient> seeds, CancellationToken cancellationToken)
    {
        var ingredients = await context.Ingredients
            .ToDictionaryAsync(ingredient => ingredient.Name, cancellationToken);

        foreach (var seed in seeds.Where(seed => !ingredients.ContainsKey(seed.Name)))
        {
            var ingredient = Valid(Ingredient.Create(seed.Name, seed.Allergens, seed.Reviewed));
            context.Ingredients.Add(ingredient);
            ingredients.Add(seed.Name, ingredient);
        }

        return ingredients;
    }

    private static void AddDish(
        CozinemaDbContext context,
        SeedDish seed,
        Dictionary<string, Title> titles,
        Dictionary<string, Ingredient> ingredients)
    {
        var dish = Valid(Dish.Create(
            Valid(Slug.Create(seed.Slug)),
            seed.Name,
            seed.Category,
            Valid(Slug.Create(seed.Illustration)),
            seed.SearchTerms));
        context.Dishes.Add(dish);

        foreach (var appearance in seed.Appearances)
        {
            var title = titles[appearance.Title];
            Valid(dish.AddAppearance(title, FindOrAddEpisode(context, title, appearance), appearance.Scene));
        }

        foreach (var recipeSeed in seed.Recipes)
        {
            context.Recipes.Add(CreateRecipe(dish, recipeSeed, ingredients));
        }
    }

    private static Episode? FindOrAddEpisode(CozinemaDbContext context, Title title, SeedAppearance appearance)
    {
        if (appearance is not { Season: { } season, Episode: { } number })
        {
            return appearance is { Season: null, Episode: null }
                ? null
                : throw new InvalidOperationException($"'{title.Name}' needs both season and episode, or neither.");
        }

        var existing = title.Episodes.FirstOrDefault(e => e.Season == season && e.Number == number);
        if (existing is not null)
        {
            return existing;
        }

        var added = Valid(title.AddEpisode(season, number));
        context.Add(added);
        return added;
    }

    private static Recipe CreateRecipe(Dish dish, SeedRecipe seed, Dictionary<string, Ingredient> ingredients)
    {
        var recipe = Valid(Recipe.Create(
            dish,
            seed.Name,
            seed.Servings,
            seed.Minutes,
            seed.Difficulty,
            seed.ContainsAlcohol,
            DateTimeOffset.UtcNow,
            seed.Description));

        foreach (var item in seed.Ingredients)
        {
            Valid(recipe.AddIngredient(
                ingredients[item.Name], item.Quantity, item.Unit, item.Note, item.Substitute));
        }

        foreach (var step in seed.Steps)
        {
            Valid(recipe.AddStep(step.Text, step.TimerSeconds));
        }

        Valid(recipe.Submit());
        Valid(recipe.Publish());
        return recipe;
    }

    // The file is part of the code, so invalid data in it is a bug and not an expected failure.
    private static T Valid<T>(Result<T> result)
        where T : notnull =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException($"Invalid seed data: {result.Error}");

    [LoggerMessage(LogLevel.Information, "Added {Added} dishes and kept {Kept} that already existed")]
    private static partial void LogDone(ILogger logger, int added, int kept);
}
