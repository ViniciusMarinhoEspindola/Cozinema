using Cozinema.Domain.Accounts;
using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class AppearanceConfiguration : IEntityTypeConfiguration<Appearance>
{
    public void Configure(EntityTypeBuilder<Appearance> builder)
    {
        builder.ToTable("appearances", table =>
        {
            table.HasCheck("starts_at_seconds", "starts_at_seconds >= 0");
            table.HasEnumCheck<Appearance, TimingStatus>("timing_status");
            table.HasCheck(
                "verified",
                "CASE WHEN timing_status = 'Verified' "
                + "THEN starts_at_seconds IS NOT NULL AND media_version IS NOT NULL AND verified_at IS NOT NULL "
                + "ELSE verified_at IS NULL AND verified_by IS NULL END");
        });

        builder.Property(appearance => appearance.Id).ValueGeneratedNever();
        builder.HasVersion();
        builder.Property(appearance => appearance.Scene).HasMaxLength(Appearance.MaxSceneLength);
        builder.Property(appearance => appearance.MediaVersion).HasMaxLength(Appearance.MaxMediaVersionLength);

        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(appearance => appearance.TitleId)
            .OnDelete(DeleteBehavior.Restrict);

        // The verification is still true without the account.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(appearance => appearance.VerifiedBy)
            .OnDelete(DeleteBehavior.SetNull);

        // Both columns, so the episode always belongs to the same title.
        builder.HasOne<Episode>()
            .WithMany()
            .HasForeignKey(appearance => new { appearance.EpisodeId, appearance.TitleId })
            .HasPrincipalKey(episode => new { episode.Id, episode.TitleId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
