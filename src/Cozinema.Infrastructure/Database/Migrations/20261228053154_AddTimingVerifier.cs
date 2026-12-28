using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddTimingVerifier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances");

            migrationBuilder.AddColumn<Guid>(
                name: "verified_by",
                table: "appearances",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_appearances_verified_by",
                table: "appearances",
                column: "verified_by");

            migrationBuilder.AddCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances",
                sql: "CASE WHEN timing_status = 'Verified' THEN starts_at_seconds IS NOT NULL AND media_version IS NOT NULL AND verified_at IS NOT NULL ELSE verified_at IS NULL AND verified_by IS NULL END");

            migrationBuilder.AddForeignKey(
                name: "fk_appearances_users_verified_by",
                table: "appearances",
                column: "verified_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_appearances_users_verified_by",
                table: "appearances");

            migrationBuilder.DropIndex(
                name: "ix_appearances_verified_by",
                table: "appearances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances");

            migrationBuilder.DropColumn(
                name: "verified_by",
                table: "appearances");

            migrationBuilder.AddCheckConstraint(
                name: "ck_appearances_verified",
                table: "appearances",
                sql: "CASE WHEN timing_status = 'Verified' THEN starts_at_seconds IS NOT NULL AND media_version IS NOT NULL AND verified_at IS NOT NULL ELSE verified_at IS NULL END");
        }
    }
}
