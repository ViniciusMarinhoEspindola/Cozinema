using System.Text;
using System.Text.Json;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Cozinema.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Seeding;

public sealed class DatabaseSeederTests(PostgresFixture postgres)
{
    // Keep in step with the seed file: a new ingredient with alcohol goes here too.
    private static readonly string[] AlcoholicIngredients = ["licor de café", "vinho tinto", "vodca"];

    private static readonly string[] Tables =
        ["titles", "episodes", "dishes", "appearances", "ingredients", "recipes", "recipe_ingredients", "recipe_steps"];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Adds_seven_dishes_with_published_recipes_and_no_time()
    {
        var database = await CreateMigratedAsync();

        await SeedAsync(database);

        await using var context = CreateContext(database);
        var dishes = await context.Dishes.Include(dish => dish.Appearances).ToListAsync(Cancellation);
        var recipes = await context.Recipes.ToListAsync(Cancellation);
        Assert.Equal(7, dishes.Count);
        Assert.All(dishes, dish =>
        {
            var appearance = Assert.Single(dish.Appearances);
            Assert.Null(appearance.StartsAtSeconds);
            Assert.Equal(TimingStatus.Unverified, appearance.TimingStatus);
            Assert.Contains(recipes, recipe => recipe.DishId == dish.Id);
        });
        Assert.All(recipes, recipe => Assert.Equal(RecipeStatus.Published, recipe.Status));
    }

    [Fact]
    public async Task Running_again_adds_nothing_and_keeps_what_was_edited()
    {
        var database = await CreateMigratedAsync();
        await SeedAsync(database);
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        await api.ExecuteAsync(
            """
            UPDATE dishes SET name = 'Edited dish' WHERE slug = 'onigiri';
            UPDATE titles SET year = 1999 WHERE slug = 'friends';
            UPDATE ingredients SET allergens = '{Fish}', allergens_reviewed = true WHERE name = 'nori';
            UPDATE recipes SET name = 'Edited recipe' WHERE name = 'Airfryer';
            DELETE FROM recipes WHERE name = 'Mercado daqui';
            UPDATE ingredients SET name = 'Edited ingredient' WHERE name = 'gelo';
            UPDATE titles SET slug = 'edited-title' WHERE slug = 'ponyo';
            """,
            Cancellation);
        var before = await CountRowsAsync(api);

        await SeedAsync(database);

        Assert.Equal(before, await CountRowsAsync(api));
        Assert.Equal("Edited dish", await api.QueryScalarAsync("SELECT name FROM dishes WHERE slug = 'onigiri'", Cancellation));
        Assert.Equal(1999, await api.QueryScalarAsync("SELECT year FROM titles WHERE slug = 'friends'", Cancellation));
        Assert.Equal(true, await api.QueryScalarAsync("SELECT allergens_reviewed FROM ingredients WHERE name = 'nori'", Cancellation));
        Assert.Equal(1L, await api.QueryScalarAsync("SELECT count(*) FROM recipes WHERE name = 'Edited recipe'", Cancellation));
        Assert.Equal(0L, await api.QueryScalarAsync("SELECT count(*) FROM recipes WHERE name IN ('Airfryer', 'Mercado daqui')", Cancellation));
    }

    [Fact]
    public async Task A_missing_dish_comes_back_and_reuses_what_exists()
    {
        var database = await CreateMigratedAsync();
        await SeedAsync(database);
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        var before = await CountRowsAsync(api);
        await api.ExecuteAsync(
            """
            DELETE FROM recipes USING dishes WHERE dish_id = dishes.id AND slug = 'omelete-com-batata-chips';
            DELETE FROM appearances USING dishes WHERE dish_id = dishes.id AND slug = 'omelete-com-batata-chips';
            DELETE FROM dishes WHERE slug = 'omelete-com-batata-chips';
            """,
            Cancellation);

        await SeedAsync(database);

        Assert.Equal(before, await CountRowsAsync(api));
    }

    [Fact]
    public async Task A_failure_saves_nothing()
    {
        var database = await CreateMigratedAsync();
        var data = SeedData.ForDevelopment();
        var repeated = data with { Dishes = [.. data.Dishes, data.Dishes[0]] };

        await Assert.ThrowsAsync<DbUpdateException>(() => DatabaseSeeder.RunAsync(
            repeated, database.ApiConnectionString, NullLogger.Instance, Cancellation));

        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        Assert.All(await CountRowsAsync(api), count => Assert.Equal(0L, count));
    }

    [Fact]
    public void Every_recipe_with_an_alcoholic_ingredient_says_so()
    {
        var recipes = SeedData.ForDevelopment().Dishes.SelectMany(dish => dish.Recipes).ToList();

        Assert.All(recipes, recipe => Assert.Equal(
            recipe.Ingredients.Any(ingredient => AlcoholicIngredients.Contains(ingredient.Name)),
            recipe.ContainsAlcohol));
        Assert.Contains(recipes, recipe => recipe.ContainsAlcohol);
    }

    [Theory]
    [InlineData("\"containsAlcohol\": false, ", "")]
    [InlineData("\"containsAlcohol\"", "\"containsAlcool\"")]
    [InlineData("\"Easy\"", "0")]
    public void A_missing_or_unknown_field_is_an_error(string text, string replacement)
    {
        const string json = """
            {
              "titles": [], "ingredients": [],
              "dishes": [{
                "slug": "a", "name": "A", "category": "Food", "illustration": "a", "appearances": [],
                "recipes": [{
                  "name": "A", "servings": 1, "minutes": 1, "difficulty": "Easy", "containsAlcohol": false, "ingredients": [], "steps": []
                }]
              }]
            }
            """;
        Assert.Single(Parse(json).Dishes);

        Assert.Throws<JsonException>(() => Parse(json.Replace(text, replacement, StringComparison.Ordinal)));

        static SeedData Parse(string text)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
            return SeedData.Parse(stream);
        }
    }

    private static Task SeedAsync(TestDatabase database) =>
        DatabaseSeeder.RunAsync(database.ApiConnectionString, NullLogger.Instance, Cancellation);

    private static CozinemaDbContext CreateContext(TestDatabase database) =>
        new(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(database.ApiConnectionString).Options);

    private static async Task<List<object?>> CountRowsAsync(NpgsqlDataSource dataSource)
    {
        var counts = new List<object?>();
        foreach (var table in Tables)
        {
            counts.Add(await dataSource.QueryScalarAsync($"SELECT count(*) FROM {table}", Cancellation));
        }

        return counts;
    }

    private async Task<TestDatabase> CreateMigratedAsync()
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await DatabaseMigrator.RunAsync(
            database.OwnerConnectionString, database.ApiConnectionString, NullLogger.Instance, Cancellation);
        return database;
    }
}
