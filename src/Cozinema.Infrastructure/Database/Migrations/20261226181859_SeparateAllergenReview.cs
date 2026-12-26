using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class SeparateAllergenReview : Migration
    {
        // Written by hand: the generated version would leave default values in the table and lose
        // the difference between "nobody reviewed it" (NULL) and "no allergens" (empty).
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE ingredients ADD COLUMN allergens_reviewed boolean;
                UPDATE ingredients
                SET allergens_reviewed = allergens IS NOT NULL, allergens = coalesce(allergens, '{}');
                ALTER TABLE ingredients
                    ALTER COLUMN allergens SET NOT NULL,
                    ALTER COLUMN allergens_reviewed SET NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE ingredients ALTER COLUMN allergens DROP NOT NULL;
                UPDATE ingredients SET allergens = NULL WHERE NOT allergens_reviewed;
                ALTER TABLE ingredients DROP COLUMN allergens_reviewed;
                """);
        }
    }
}
