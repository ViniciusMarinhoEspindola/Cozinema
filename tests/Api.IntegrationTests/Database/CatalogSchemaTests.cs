using Cozinema.Domain;
using Cozinema.Domain.Accounts;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

/// <summary>Writes straight to the database, because its constraints cannot depend on the Domain.</summary>
public sealed class CatalogSchemaTests(CatalogSchemaTests.CatalogDatabase database)
    : IClassFixture<CatalogSchemaTests.CatalogDatabase>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Catalog_is_read_back_as_it_was_saved()
    {
        await using var context = database.CreateContext();

        var title = await context.Titles.Include(t => t.Episodes)
            .SingleAsync(t => t.Slug == Value(Slug.Create("aurora")), Cancellation);
        var dish = await context.Dishes.Include(d => d.Appearances).SingleAsync(Cancellation);
        var recipe = await context.Recipes.Include(r => r.Ingredients).Include(r => r.Steps)
            .SingleAsync(Cancellation);

        var episode = Assert.Single(title.Episodes);
        Assert.Equal((TitleType.Series, true, null), (title.Type, title.IsAnime, title.Year));
        Assert.Equal((5, 9), (episode.Season, episode.Number));

        var appearance = Assert.Single(dish.Appearances);
        Assert.Equal((title.Id, episode.Id), (appearance.TitleId, appearance.EpisodeId));
        Assert.Equal((60, TimingStatus.Verified), (appearance.StartsAtSeconds, appearance.TimingStatus));

        Assert.Equal((RecipeStatus.Draft, true), (recipe.Status, recipe.ContainsAlcohol));
        Assert.Equal((0.5m, Unit.Cup), (recipe.Ingredients.First().Quantity, recipe.Ingredients.First().Unit));
        Assert.Equal("Mix.", Assert.Single(recipe.Steps).Text);
    }

    [Fact]
    public async Task Ingredient_without_review_differs_from_one_without_allergens()
    {
        await using var context = database.CreateContext();

        var ingredients = await context.Ingredients.ToDictionaryAsync(i => i.Name, Cancellation);

        Assert.False(ingredients["not reviewed"].AllergensReviewed);
        Assert.Equal([Allergen.Cereals], ingredients["not reviewed"].Allergens);
        Assert.True(ingredients["no allergens"].AllergensReviewed);
        Assert.Equal([], ingredients["no allergens"].Allergens);
        Assert.Equal([Allergen.Eggs, Allergen.Milk], ingredients["with allergens"].Allergens);
    }

    [Theory]
    [InlineData("UPDATE titles SET slug = 'Not a slug' WHERE slug = 'aurora'", "ck_titles_slug")]
    [InlineData("UPDATE titles SET slug = 'aurora' WHERE slug = 'boreal'", "ix_titles_slug")]
    [InlineData("UPDATE titles SET name = ' '", "ck_titles_name")]
    [InlineData("UPDATE titles SET type = 'Anime'", "ck_titles_type")]
    [InlineData("UPDATE titles SET year = 1887", "ck_titles_year")]
    [InlineData("UPDATE episodes SET season = 0", "ck_episodes_season")]
    [InlineData("UPDATE episodes SET number = 0", "ck_episodes_number")]
    [InlineData(
        "INSERT INTO episodes SELECT gen_random_uuid(), title_id, season, number FROM episodes",
        "ix_episodes_title_id_season_number")]
    [InlineData("UPDATE dishes SET slug = 'Not a slug'", "ck_dishes_slug")]
    [InlineData(
        "INSERT INTO dishes SELECT gen_random_uuid(), slug, name, category, illustration FROM dishes",
        "ix_dishes_slug")]
    [InlineData("UPDATE dishes SET name = ''", "ck_dishes_name")]
    [InlineData("UPDATE dishes SET category = 'Dessert'", "ck_dishes_category")]
    [InlineData("UPDATE dishes SET illustration = '../file.svg'", "ck_dishes_illustration")]
    [InlineData(
        "UPDATE appearances SET title_id = (SELECT id FROM titles WHERE slug = 'boreal')",
        "fk_appearances_episodes_episode_id_title_id")]
    [InlineData("UPDATE appearances SET starts_at_seconds = -1", "ck_appearances_starts_at_seconds")]
    [InlineData("UPDATE appearances SET timing_status = 'Maybe', verified_at = NULL", "ck_appearances_timing_status")]
    [InlineData("UPDATE appearances SET starts_at_seconds = NULL", "ck_appearances_verified")]
    [InlineData("UPDATE appearances SET media_version = NULL", "ck_appearances_verified")]
    [InlineData("UPDATE appearances SET verified_at = NULL", "ck_appearances_verified")]
    [InlineData("UPDATE appearances SET timing_status = 'Unverified'", "ck_appearances_verified")]
    [InlineData("UPDATE appearances SET timing_status = 'Unverified', verified_at = NULL", "ck_appearances_verified")]
    [InlineData("UPDATE appearances SET verified_by = gen_random_uuid()", "fk_appearances_users_verified_by")]
    [InlineData("UPDATE recipes SET name = ''", "ck_recipes_name")]
    [InlineData("UPDATE recipes SET servings = 0", "ck_recipes_servings")]
    [InlineData("UPDATE recipes SET minutes = 0", "ck_recipes_minutes")]
    [InlineData("UPDATE recipes SET difficulty = 'Impossible'", "ck_recipes_difficulty")]
    [InlineData("UPDATE recipes SET status = 'Public'", "ck_recipes_status")]
    [InlineData("UPDATE recipes SET revision_of_id = id, status = 'Pending'", "ck_recipes_revision")]
    [InlineData("UPDATE recipes SET revision_of_id = gen_random_uuid()", "fk_recipes_recipes_revision_of_id")]
    [InlineData(
        """
        INSERT INTO recipes
            (id, dish_id, name, servings, minutes, difficulty, contains_alcohol, status, edited_at, revision_of_id)
        SELECT gen_random_uuid(), dish_id, name, 1, 1, 'Easy', false, 'Draft', now(), id
        FROM recipes, generate_series(1, 2)
        """,
        "ix_recipes_revision_of_id")]
    [InlineData("UPDATE recipe_ingredients SET position = 0", "ck_recipe_ingredients_position")]
    [InlineData("UPDATE recipe_ingredients SET position = 101", "ck_recipe_ingredients_position")]
    [InlineData("UPDATE recipe_ingredients SET quantity = 0", "ck_recipe_ingredients_quantity")]
    [InlineData("UPDATE recipe_ingredients SET unit = 'Bucket'", "ck_recipe_ingredients_unit")]
    [InlineData("UPDATE recipe_ingredients SET quantity = NULL", "ck_recipe_ingredients_unit_quantity")]
    [InlineData("UPDATE recipe_steps SET position = 0", "ck_recipe_steps_position")]
    [InlineData("UPDATE recipe_steps SET position = 31", "ck_recipe_steps_position")]
    [InlineData("UPDATE recipe_steps SET text = ''", "ck_recipe_steps_text")]
    [InlineData("UPDATE recipe_steps SET timer_seconds = 0", "ck_recipe_steps_timer_seconds")]
    [InlineData("UPDATE ingredients SET name = ''", "ck_ingredients_name")]
    [InlineData("UPDATE ingredients SET name = 'same'", "ix_ingredients_name")]
    [InlineData("UPDATE ingredients SET allergens = '{Latex}'", "ck_ingredients_allergens")]
    [InlineData("UPDATE ingredients SET allergens = '{NULL}'", "ck_ingredients_allergens")]
    [InlineData("DELETE FROM titles", "fk_episodes_titles_title_id")]
    [InlineData("DELETE FROM recipes; DELETE FROM dishes", "fk_appearances_dishes_dish_id")]
    [InlineData("DELETE FROM appearances; DELETE FROM dishes", "fk_recipes_dishes_dish_id")]
    [InlineData("DELETE FROM ingredients", "fk_recipe_ingredients_ingredients_ingredient_id")]
    public async Task Database_rejects_invalid_data(string sql, string constraint)
    {
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var error = await Assert.ThrowsAsync<PostgresException>(() => dataSource.ExecuteAsync(sql, Cancellation));

        Assert.Equal(constraint, error.ConstraintName);
    }

    [Theory]
    [InlineData("name, allergens", "'extra', '{}'", "allergens_reviewed")]
    [InlineData("name, allergens_reviewed", "'extra', true", "allergens")]
    public async Task Allergens_have_no_default_value(string columns, string values, string missing)
    {
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var error = await Assert.ThrowsAsync<PostgresException>(() => dataSource.ExecuteAsync(
            $"INSERT INTO ingredients (id, {columns}) VALUES (gen_random_uuid(), {values})", Cancellation));

        Assert.Equal((PostgresErrorCodes.NotNullViolation, missing), (error.SqlState, error.ColumnName));
    }

    [Fact]
    public async Task Alcohol_has_no_default_value()
    {
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var error = await Assert.ThrowsAsync<PostgresException>(() => dataSource.ExecuteAsync(
            """
            INSERT INTO recipes (id, dish_id, name, servings, minutes, difficulty, status, edited_at)
            SELECT gen_random_uuid(), id, 'Sample', 1, 1, 'Easy', 'Draft', now() FROM dishes
            """,
            Cancellation));

        Assert.Equal((PostgresErrorCodes.NotNullViolation, "contains_alcohol"), (error.SqlState, error.ColumnName));
    }

    private static T Value<T>(Result<T> result)
        where T : notnull =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.ToString());

    public sealed class CatalogDatabase(PostgresFixture postgres) : IAsyncLifetime
    {
        public string ConnectionString { get; private set; } = "";

        public async ValueTask InitializeAsync()
        {
            ConnectionString = (await postgres.CreateDatabaseAsync(Cancellation)).OwnerConnectionString;
            await using var context = CreateContext();
            await context.Database.MigrateAsync(Cancellation);

            var series = Value(Title.Create(Value(Slug.Create("aurora")), "Aurora", TitleType.Series, isAnime: true));
            var episode = Value(series.AddEpisode(5, 9));
            var movie = Value(Title.Create(Value(Slug.Create("boreal")), "Boreal", TitleType.Movie, isAnime: false));

            var slug = Value(Slug.Create("sample"));
            var dish = Value(Dish.Create(slug, "Sample dish", DishCategory.Food, slug));
            var appearance = Value(dish.AddAppearance(series, episode, mediaVersion: "Blu-ray"));
            Value(appearance.SetStart(60));
            var verifier = Value(User.Create("google", "ana@example.com", "Ana", DateTimeOffset.UtcNow));
            context.Users.Add(verifier);
            Value(appearance.VerifyTiming(verifier.Id, DateTimeOffset.UtcNow));

            var ingredient = Value(Ingredient.Create("with allergens", [Allergen.Milk, Allergen.Eggs], true));
            var recipe = Value(Recipe.Create(
                dish, "Sample", 1, 10, Difficulty.Easy, containsAlcohol: true, DateTimeOffset.UtcNow));
            Value(recipe.AddIngredient(ingredient, 0.5m, Unit.Cup));
            Value(recipe.AddStep("Mix."));

            context.AddRange(series, movie, dish, recipe, ingredient);
            context.AddRange(
                Value(Ingredient.Create("no allergens", [], true)),
                Value(Ingredient.Create("not reviewed", [Allergen.Cereals], false)));
            await context.SaveChangesAsync(Cancellation);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        internal CozinemaDbContext CreateContext() =>
            new(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(ConnectionString).Options);
    }
}
