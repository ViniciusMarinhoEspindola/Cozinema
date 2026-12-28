using Cozinema.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasNotBlankCheck("google_subject");
            table.HasNotBlankCheck("email");
            table.HasNotBlankCheck("display_name");
            table.HasEnumCheck<User, Role>("role");
        });

        builder.Property(user => user.Id).ValueGeneratedNever();
        builder.HasIndex(user => user.GoogleSubject).IsUnique();
        builder.Property(user => user.GoogleSubject).HasMaxLength(User.MaxGoogleSubjectLength);
        builder.Property(user => user.Email).HasMaxLength(User.MaxEmailLength);
        builder.Property(user => user.DisplayName).HasMaxLength(User.MaxDisplayNameLength);
    }
}
