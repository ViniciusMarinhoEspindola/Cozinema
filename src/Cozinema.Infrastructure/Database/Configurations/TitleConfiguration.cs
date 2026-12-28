using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class TitleConfiguration : IEntityTypeConfiguration<Title>
{
    public void Configure(EntityTypeBuilder<Title> builder)
    {
        builder.ToTable("titles", table =>
        {
            table.HasSlugCheck("slug");
            table.HasNotBlankCheck("name");
            table.HasEnumCheck<Title, TitleType>("type");
            table.HasCheck("year", $"year >= {Title.MinYear}");
        });

        builder.Property(title => title.Id).ValueGeneratedNever();
        builder.HasVersion();
        builder.HasIndex(title => title.Slug).IsUnique();
        builder.Property(title => title.Name).HasMaxLength(Title.MaxNameLength);
        builder.Property(title => title.OriginalName).HasMaxLength(Title.MaxNameLength);

        builder.HasSearchColumn("SearchText", "name || ' ' || coalesce(original_name, '')");

        builder.HasMany(title => title.Episodes)
            .WithOne()
            .HasForeignKey(episode => episode.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
