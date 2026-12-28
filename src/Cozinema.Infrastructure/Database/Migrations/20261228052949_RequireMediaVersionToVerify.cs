using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RequireMediaVersionToVerify : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances");

            // Without the version, nobody can tell which video the time was checked in.
            migrationBuilder.Sql(
                """
                UPDATE appearances SET timing_status = 'Unverified', verified_at = NULL
                WHERE timing_status = 'Verified' AND media_version IS NULL;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances",
                sql: "CASE WHEN timing_status = 'Verified' THEN starts_at_seconds IS NOT NULL AND media_version IS NOT NULL AND verified_at IS NOT NULL ELSE verified_at IS NULL END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances");

            migrationBuilder.AddCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances",
                sql: "CASE WHEN timing_status = 'Verified' THEN starts_at_seconds IS NOT NULL AND verified_at IS NOT NULL ELSE verified_at IS NULL END");
        }
    }
}
