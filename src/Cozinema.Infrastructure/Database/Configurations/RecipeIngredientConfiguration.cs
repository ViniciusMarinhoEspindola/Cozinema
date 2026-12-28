using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("recipe_ingredients", table =>
        {
            table.HasCheck("position", $"position BETWEEN 1 AND {Recipe.MaxIngredients}");
            table.HasCheck("quantity", "quantity > 0");
            table.HasEnumCheck<RecipeIngredient, Unit>("unit");
            table.HasCheck("unit_quantity", "unit IS NULL OR quantity IS NOT NULL");
        });

        builder.HasKey(ingredient => new { ingredient.RecipeId, ingredient.Position });
        builder.Property(ingredient => ingredient.Position).ValueGeneratedNever();
        builder.Property(ingredient => ingredient.Quantity).HasPrecision(9, RecipeIngredient.QuantityDecimals);
        builder.Property(ingredient => ingredient.Note).HasMaxLength(RecipeIngredient.MaxNoteLength);
        builder.Property(ingredient => ingredient.Substitute).HasMaxLength(RecipeIngredient.MaxSubstituteLength);

        builder.HasOne<Ingredient>()
            .WithMany()
            .HasForeignKey(ingredient => ingredient.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
