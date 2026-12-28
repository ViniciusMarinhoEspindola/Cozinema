using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.ToTable("dishes", table =>
        {
            table.HasSlugCheck("slug");
            table.HasNotBlankCheck("name");
            table.HasEnumCheck<Dish, DishCategory>("category");
            table.HasSlugCheck("illustration");
        });

        builder.Property(dish => dish.Id).ValueGeneratedNever();
        builder.HasVersion();
        builder.HasIndex(dish => dish.Slug).IsUnique();
        builder.Property(dish => dish.Name).HasMaxLength(Dish.MaxNameLength);
        builder.Property(dish => dish.SearchTerms).HasMaxLength(Dish.MaxSearchTermsLength);

        builder.HasSearchColumn("SearchName", "name");
        builder.HasSearchColumn("SearchExtra", "coalesce(search_terms, '')");

        builder.HasMany(dish => dish.Appearances)
            .WithOne()
            .HasForeignKey(appearance => appearance.DishId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
