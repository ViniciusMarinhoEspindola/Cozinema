using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Api.IntegrationTests.Catalog;

/// <summary>The API over a small made-up catalog, with something hidden in every way it can be hidden.</summary>
public sealed class CatalogApi(PostgresFixture postgres) : IAsyncLifetime
{
    /// <summary>Part of every text that must never be in a response.</summary>
    public const string Secret = "SECRET";

    private readonly Dictionary<string, Guid> _recipes = [];
    private ApiFactory? _api;

    public HttpClient Client { get; private set; } = null!;

    /// <summary>Ids of the recipes by name.</summary>
    public IReadOnlyDictionary<string, Guid> Recipes => _recipes;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var database = await postgres.CreateMigratedDatabaseAsync(cancellationToken);
        await using (var context = new CozinemaDbContext(
            new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(database.ApiConnectionString).Options))
        {
            Fill(context);
            await context.SaveChangesAsync(cancellationToken);
        }

        _api = new ApiFactory(database.ApiConnectionString);
        Client = _api.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }
    }

    public async Task<JsonElement> GetAsync(string path)
    {
        using var response = await Client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(Secret, body.GetRawText(), StringComparison.OrdinalIgnoreCase);
        return body;
    }

    /// <summary>What does not exist and what is not public must look the same.</summary>
    public async Task AssertNotFoundAsync(string path)
    {
        using var response = await Client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(
            ["code", "status", "title", "traceId", "type"],
            problem.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal("not_found", problem.GetProperty("code").GetString());
        Assert.Equal("Not Found", problem.GetProperty("title").GetString());
    }

    private void Fill(CozinemaDbContext context)
    {
        var aurora = Value(Title.Create(
            Value(Slug.Create("aurora")), "Aurora", TitleType.Series, isAnime: true, originalName: "Ōrora"));
        var episode = Value(aurora.AddEpisode(5, 9));
        var boreal = Value(Title.Create(
            Value(Slug.Create("boreal")), "Boreal", TitleType.Movie, isAnime: false, year: 2001));
        var hidden = Value(Title.Create(
            Value(Slug.Create("hidden")), $"{Secret} title", TitleType.Movie, isAnime: false));
        context.Titles.AddRange(aurora, boreal, hidden);

        var flour = Value(Ingredient.Create("flour", [Allergen.Cereals], allergensReviewed: true));
        var egg = Value(Ingredient.Create("egg", [Allergen.Eggs], allergensReviewed: true));
        var water = Value(Ingredient.Create("water", [], allergensReviewed: true));
        var sauce = Value(Ingredient.Create("sauce", [Allergen.Soy], allergensReviewed: false));
        var spice = Value(Ingredient.Create("spice", [], allergensReviewed: false));
        context.Ingredients.AddRange(flour, egg, water, sauce, spice);

        var pie = AddDish("pie", "Pie");
        Value(Value(pie.AddAppearance(aurora, episode, "The pie falls.", "Extended")).SetStart(60));
        Value(pie.Appearances.Single().VerifyTiming(DateTimeOffset.UtcNow));
        Value(Value(pie.AddAppearance(boreal)).SetStart(90));
        AddRecipe(pie, "Classic", RecipeStatus.Published, containsAlcohol: true, flour, egg, water);
        foreach (var status in Enum.GetValues<RecipeStatus>().Where(status => status != RecipeStatus.Published))
        {
            AddRecipe(pie, $"{Secret} {status}", status, containsAlcohol: false, flour);

            var unpublished = AddDish($"only-{status}".ToLowerInvariant(), $"{Secret} dish {status}");
            Value(unpublished.AddAppearance(aurora));
            Value(unpublished.AddAppearance(hidden));
            AddRecipe(unpublished, $"{Secret} only {status}", status, containsAlcohol: false, flour);
        }

        var withoutScene = AddDish("without-scene", $"{Secret} dish without scene");
        AddRecipe(withoutScene, "Without scene", RecipeStatus.Published, containsAlcohol: false, water);

        var withoutRecipe = AddDish("without-recipe", $"{Secret} dish without recipe");
        Value(withoutRecipe.AddAppearance(aurora));

        var soup = AddDish("soup", "Soup");
        Value(soup.AddAppearance(aurora));
        AddRecipe(soup, "Partly reviewed", RecipeStatus.Published, containsAlcohol: false, flour, sauce, egg);
        AddRecipe(soup, "Not reviewed", RecipeStatus.Published, containsAlcohol: false, spice);
        AddRecipe(soup, "No allergens", RecipeStatus.Published, containsAlcohol: false, water);

        var lemonade = AddDish("agua-de-limao", "Água de limão");
        Value(lemonade.AddAppearance(aurora));
        AddRecipe(lemonade, "Lemonade", RecipeStatus.Published, containsAlcohol: false, water);

        Dish AddDish(string slug, string name)
        {
            var dish = Value(Dish.Create(
                Value(Slug.Create(slug)), name, DishCategory.Food, Value(Slug.Create("plate")), $"{Secret} terms"));
            context.Dishes.Add(dish);
            return dish;
        }

        void AddRecipe(
            Dish dish, string name, RecipeStatus status, bool containsAlcohol, params Ingredient[] ingredients)
        {
            var recipe = Value(Recipe.Create(dish, name, 2, 30, Difficulty.Easy, containsAlcohol, "Short text."));
            foreach (var ingredient in ingredients)
            {
                // Only the flour has every field, so both cases are covered.
                Value(ingredient == flour
                    ? recipe.AddIngredient(ingredient, 0.5m, Unit.Cup, "sifted", "corn flour")
                    : recipe.AddIngredient(ingredient));
            }

            Value(recipe.AddStep("Mix."));
            Value(recipe.AddStep("Bake.", 600));
            Move(recipe, status);
            context.Recipes.Add(recipe);
            _recipes.Add(name, recipe.Id);
        }
    }

    private static void Move(Recipe recipe, RecipeStatus status)
    {
        if (status == RecipeStatus.Draft)
        {
            return;
        }

        Value(recipe.Submit());
        if (status == RecipeStatus.Rejected)
        {
            Value(recipe.Reject());
        }

        if (status is RecipeStatus.Published or RecipeStatus.Archived)
        {
            Value(recipe.Publish());
        }

        if (status == RecipeStatus.Archived)
        {
            Value(recipe.Archive());
        }

        Assert.Equal(status, recipe.Status);
    }

    private static T Value<T>(Result<T> result)
        where T : notnull =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.Message);
}
