using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class EpisodeConfiguration : IEntityTypeConfiguration<Episode>
{
    public void Configure(EntityTypeBuilder<Episode> builder)
    {
        builder.ToTable("episodes", table =>
        {
            table.HasCheck("season", "season > 0");
            table.HasCheck("number", "number > 0");
        });

        builder.Property(episode => episode.Id).ValueGeneratedNever();
        builder.HasVersion();
        builder.HasIndex(episode => new { episode.TitleId, episode.Season, episode.Number }).IsUnique();
    }
}
