using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database.Configurations;

internal sealed class RecipeStepConfiguration : IEntityTypeConfiguration<RecipeStep>
{
    public void Configure(EntityTypeBuilder<RecipeStep> builder)
    {
        builder.ToTable("recipe_steps", table =>
        {
            table.HasCheck("position", $"position BETWEEN 1 AND {Recipe.MaxSteps}");
            table.HasNotBlankCheck("text");
            table.HasCheck("timer_seconds", "timer_seconds > 0");
        });

        builder.HasKey(step => new { step.RecipeId, step.Position });
        builder.Property(step => step.Position).ValueGeneratedNever();
        builder.Property(step => step.Text).HasMaxLength(RecipeStep.MaxTextLength);
    }
}
