using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable("ingredients", table =>
        {
            table.HasNotBlankCheck("name");
            table.HasCheck("allergens", $"allergens <@ ARRAY[{Checks.Names<Allergen>()}]::text[]");
        });

        builder.Property(ingredient => ingredient.Id).ValueGeneratedNever();
        builder.HasIndex(ingredient => ingredient.Name).IsUnique();
        builder.Property(ingredient => ingredient.Name).HasMaxLength(Ingredient.MaxNameLength);

        // NULL means that nobody reviewed the ingredient. An empty array means reviewed, without allergens.
        builder.PrimitiveCollection(ingredient => ingredient.Allergens)
            .ElementType(element => element.HasConversion<string>());
    }
}
