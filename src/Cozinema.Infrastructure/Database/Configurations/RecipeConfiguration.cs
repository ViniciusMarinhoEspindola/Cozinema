using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("recipes", table =>
        {
            table.HasNotBlankCheck("name");
            table.HasCheck("servings", "servings > 0");
            table.HasCheck("minutes", "minutes > 0");
            table.HasEnumCheck<Recipe, Difficulty>("difficulty");
            table.HasEnumCheck<Recipe, RecipeStatus>("status");
        });

        builder.Property(recipe => recipe.Id).ValueGeneratedNever();
        builder.Property(recipe => recipe.Name).HasMaxLength(Recipe.MaxNameLength);
        builder.Property(recipe => recipe.Description).HasMaxLength(Recipe.MaxDescriptionLength);

        builder.HasOne<Dish>()
            .WithMany()
            .HasForeignKey(recipe => recipe.DishId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(recipe => recipe.Ingredients)
            .WithOne()
            .HasForeignKey(ingredient => ingredient.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(recipe => recipe.Steps)
            .WithOne()
            .HasForeignKey(step => step.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
