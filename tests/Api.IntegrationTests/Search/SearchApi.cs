using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Api.IntegrationTests.Search;

/// <summary>The API over a made-up catalog in which one dish appears in two titles.</summary>
public sealed class SearchApi(PostgresFixture postgres) : IAsyncLifetime
{
    private ApiFactory? _api;

    public TestDatabase Database { get; private set; } = null!;

    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        Database = await postgres.CreateMigratedDatabaseAsync(cancellationToken);
        await using (var context = new CozinemaDbContext(
            new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(Database.ApiConnectionString).Options))
        {
            Fill(context);
            await context.SaveChangesAsync(cancellationToken);
        }

        _api = new ApiFactory(Database.ApiConnectionString);
        Client = _api.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }
    }

    public Task<JsonElement> SearchAsync(string text, string filters = "") => SearchAsync(Client, text, filters);

    public static async Task<JsonElement> SearchAsync(HttpClient client, string text, string filters = "")
    {
        using var response = await client.GetAsync(
            $"/api/v1/search?q={Uri.EscapeDataString(text)}{filters}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public static string Slugs(JsonElement results) =>
        string.Join(' ', results.GetProperty("items").EnumerateArray().Select(dish => dish.GetProperty("slug").GetString()));

    private static void Fill(CozinemaDbContext context)
    {
        var aurora = Value(Title.Create(
            Value(Slug.Create("aurora")), "Aurora", TitleType.Series, isAnime: false, originalName: "Morgenröte"));
        var boreal = Value(Title.Create(Value(Slug.Create("boreal")), "Boreal", TitleType.Series, isAnime: true, originalName: "北のポニョ"));
        var comet = Value(Title.Create(Value(Slug.Create("cometa")), "Cometa 100%", TitleType.Movie, isAnime: false));
        context.Titles.AddRange(aurora, boreal, comet);
        var auroraEpisode = Value(aurora.AddEpisode(5, 9));
        var borealEpisode = Value(boreal.AddEpisode(1, 2));

        var flour = AddIngredient("farinha");
        var guava = AddIngredient("goiabada cascão");
        var secret = AddIngredient("segredo");

        var shared = AddDish("torta", "Torta de maçã", DishCategory.Food, "sobremesa");
        Value(shared.AddAppearance(aurora, auroraEpisode));
        Value(shared.AddAppearance(boreal, borealEpisode));
        AddRecipe(shared, RecipeStatus.Published, flour, guava);
        foreach (var status in Enum.GetValues<RecipeStatus>().Where(status => status != RecipeStatus.Published))
        {
            AddRecipe(shared, status, secret);

            var hidden = AddDish($"escondido-{status}".ToLowerInvariant(), "Torta escondida", DishCategory.Food, null);
            Value(hidden.AddAppearance(aurora));
            AddRecipe(hidden, status, flour);
        }

        // The word "cometa" is in the name of one, in the title of both and in the extra words of the third.
        var named = AddDish("suco-cometa", "Suco cometa", DishCategory.Drink, null);
        Value(named.AddAppearance(comet));
        AddRecipe(named, RecipeStatus.Published, flour);
        var titled = AddDish("bolo", "Bolo", DishCategory.Food, null);
        Value(titled.AddAppearance(comet));
        AddRecipe(titled, RecipeStatus.Published, flour);
        var extra = AddDish("arroz", "Arroz", DishCategory.Food, "cometa");
        Value(extra.AddAppearance(boreal));
        AddRecipe(extra, RecipeStatus.Published, flour);

        Ingredient AddIngredient(string name)
        {
            var ingredient = Value(Ingredient.Create(name, [], allergensReviewed: true));
            context.Ingredients.Add(ingredient);
            return ingredient;
        }

        Dish AddDish(string slug, string name, DishCategory category, string? searchTerms)
        {
            var dish = Value(Dish.Create(
                Value(Slug.Create(slug)), name, category, Value(Slug.Create("prato")), searchTerms));
            context.Dishes.Add(dish);
            return dish;
        }

        void AddRecipe(Dish dish, RecipeStatus status, params Ingredient[] ingredients)
        {
            var recipe = Value(Recipe.Create(dish, "Receita", 1, 1, Difficulty.Easy, containsAlcohol: false, DateTimeOffset.UtcNow));
            foreach (var ingredient in ingredients)
            {
                Value(recipe.AddIngredient(ingredient, substitute: "baunilha"));
            }

            Value(recipe.AddStep("Misture."));
            RecipeStatuses.Move(recipe, status);
            context.Recipes.Add(recipe);
        }
    }

    private static T Value<T>(Result<T> result)
        where T : notnull =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.Message);
}
