using Cozinema.Domain.Accounts;
using Cozinema.Domain.Catalog;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Database;

internal sealed class CozinemaDbContext(DbContextOptions<CozinemaDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<Title> Titles => Set<Title>();

    public DbSet<Dish> Dishes => Set<Dish>();

    public DbSet<Ingredient> Ingredients => Set<Ingredient>();

    public DbSet<Recipe> Recipes => Set<Recipe>();

    public DbSet<User> Users => Set<User>();

    /// <summary>Keys that protect the session cookie.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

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
