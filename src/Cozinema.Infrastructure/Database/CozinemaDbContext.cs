using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Database;

internal sealed class CozinemaDbContext(DbContextOptions<CozinemaDbContext> options) : DbContext(options)
{
    public DbSet<Title> Titles => Set<Title>();

    public DbSet<Dish> Dishes => Set<Dish>();

    public DbSet<Ingredient> Ingredients => Set<Ingredient>();

    public DbSet<Recipe> Recipes => Set<Recipe>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Slug>().HaveConversion<SlugConverter>().HaveMaxLength(Slug.MaxLength);

        // The name of an enum value survives a change in the order of the values.
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        SearchFunctions.Map(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CozinemaDbContext).Assembly);
        SnakeCaseNames.Apply(modelBuilder.Model);
    }
}
