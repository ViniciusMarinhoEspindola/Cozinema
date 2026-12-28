using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Cozinema.Api.IntegrationTests.Accounts;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.CatalogAdmin;

/// <summary>The API with an empty catalog. Each test signs in with its own account, which has its own limits.</summary>
public sealed class AdminApi(PostgresFixture postgres) : IAsyncLifetime
{
    private TestDatabase _database = null!;
    private LoginApi _api = null!;
    private int _accounts;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        _api = await LoginApi.StartAsync(_database.ApiConnectionString);
    }

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    public async Task<AdminClient> SignInAsync(string role = "Administrator")
    {
        var account = $"google-{Interlocked.Increment(ref _accounts)}";
        _api.Google.Claims["sub"] = account;
        _api.Google.Claims["email"] = $"{account}@example.com";
        var browser = _api.CreateBrowser();
        using var login = await _api.LoginAsync(browser);
        await using var data = NpgsqlDataSource.Create(_database.ApiConnectionString);
        await data.ExecuteAsync(
            $"UPDATE users SET role = '{role}' WHERE google_subject = '{account}'", Cancellation);
        return new AdminClient(browser);
    }

    /// <summary>Puts a dish on the site, or almost: without a recipe, it has everything else.</summary>
    public async Task<Dish> AddDishAsync(string slug, Guid titleId, Guid? episodeId = null, bool published = true)
    {
        await using var context = CreateContext();
        var title = await context.Titles.Include(title => title.Episodes)
            .SingleAsync(title => title.Id == titleId, Cancellation);
        var dish = Value(Dish.Create(Value(Slug.Create(slug)), slug, DishCategory.Food, Value(Slug.Create("plate"))));
        Value(dish.AddAppearance(title, title.Episodes.SingleOrDefault(episode => episode.Id == episodeId)));
        context.Dishes.Add(dish);
        if (published)
        {
            var salt = Value(Ingredient.Create($"salt for {slug}", [], allergensReviewed: true));
            context.Ingredients.Add(salt);
            context.Recipes.Add(NewRecipe(dish, salt, RecipeStatus.Published));
        }

        await context.SaveChangesAsync(Cancellation);
        return dish;
    }

    /// <summary>A recipe in any status, for a dish and an ingredient that exist.</summary>
    public async Task AddRecipeAsync(Guid dishId, Guid ingredientId, RecipeStatus status)
    {
        await using var context = CreateContext();
        context.Recipes.Add(NewRecipe(
            await context.Dishes.SingleAsync(dish => dish.Id == dishId, Cancellation),
            await context.Ingredients.SingleAsync(ingredient => ingredient.Id == ingredientId, Cancellation),
            status));
        await context.SaveChangesAsync(Cancellation);
    }

    internal CozinemaDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(_database.ApiConnectionString).Options);

    private static Recipe NewRecipe(Dish dish, Ingredient ingredient, RecipeStatus status)
    {
        var recipe = Value(Recipe.Create(
            dish, "Sample", 2, 30, Difficulty.Easy, containsAlcohol: false, DateTimeOffset.UtcNow));
        Value(recipe.AddIngredient(ingredient));
        Value(recipe.AddStep("Mix."));
        RecipeStatuses.Move(recipe, status);
        return recipe;
    }

    private static T Value<T>(Result<T> result)
        where T : notnull =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.Message);
}

/// <summary>Someone who is signed in and uses the administration routes.</summary>
public sealed class AdminClient(HttpClient browser)
{
    private const string Root = "/api/v1/admin";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public Task<Answer> GetAsync(string path) => SendAsync(HttpMethod.Get, path);

    public Task<Answer> PostAsync(string path, object body) => SendAsync(HttpMethod.Post, path, body);

    /// <summary>For what only needs the version that the person saw.</summary>
    public Task<Answer> PostAsync(string path, uint version) =>
        SendAsync(HttpMethod.Post, $"{path}?version={version}");

    public Task<Answer> PutAsync(string path, uint version, object body) =>
        SendAsync(HttpMethod.Put, $"{path}?version={version}", body);

    public Task<Answer> DeleteAsync(string path, uint version) =>
        SendAsync(HttpMethod.Delete, $"{path}?version={version}");

    /// <summary>What everybody sees.</summary>
    public async Task<JsonElement> GetPublicAsync(string path) =>
        await browser.GetFromJsonAsync<JsonElement>($"/api/v1{path}", Cancellation);

    public async Task<HttpStatusCode> GetPublicStatusAsync(string path)
    {
        using var response = await browser.GetAsync($"/api/v1{path}", Cancellation);
        return response.StatusCode;
    }

    /// <param name="method">HTTP method.</param>
    /// <param name="path">What comes after "/admin".</param>
    /// <param name="body">JSON as it is when it is text. Otherwise, what becomes JSON.</param>
    public async Task<Answer> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, Root + path);
        if (body is not null)
        {
            request.Content = new StringContent(
                body as string ?? JsonSerializer.Serialize(body, JsonSerializerOptions.Web),
                Encoding.UTF8,
                "application/json");
        }

        using var response = await browser.SendAsync(request, Cancellation);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        return new Answer(
            response.StatusCode,
            response.StatusCode == HttpStatusCode.NoContent
                ? default
                : await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation),
            response.Headers.Location?.ToString());
    }
}

public sealed record Answer(HttpStatusCode Status, JsonElement Body, string? Location)
{
    public Guid Id => Body.GetProperty("id").GetGuid();

    public uint Version => Body.GetProperty("version").GetUInt32();

    public JsonElement this[string name] => Body.GetProperty(name);

    public Answer ShouldBe(HttpStatusCode status)
    {
        Assert.True(Status == status, $"{Status}: {Body}");
        return this;
    }

    /// <param name="status">Expected status.</param>
    /// <param name="code">Stable code of the error.</param>
    /// <param name="fields">Fields with a message, when the error points to them.</param>
    public void ShouldFail(HttpStatusCode status, string code, params string[] fields)
    {
        ShouldBe(status);
        Assert.Equal(code, Body.GetProperty("code").GetString());
        Assert.Equal(
            fields,
            Body.TryGetProperty("errors", out var errors) ? errors.EnumerateObject().Select(field => field.Name) : []);
    }
}
