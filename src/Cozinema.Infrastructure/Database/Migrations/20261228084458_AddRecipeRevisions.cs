using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <summary>
    /// Changes to a published recipe wait in a revision, a draft of their own. The version of the row is the xmin
    /// column, which every table already has.
    /// </summary>
    public partial class AddRecipeRevisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_recipe_ingredients_position",
                table: "recipe_ingredients");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "edited_at",
                table: "recipes",
                type: "timestamp with time zone",
                nullable: true);

            // The id has the date of creation. The clock only covers an id that was not created by the API.
            migrationBuilder.Sql("UPDATE recipes SET edited_at = coalesce(uuid_extract_timestamp(id), now());");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "edited_at",
                table: "recipes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "revision_of_id",
                table: "recipes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_recipes_revision_of_id",
                table: "recipes",
                column: "revision_of_id",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_recipes_revision",
                table: "recipes",
                sql: "revision_of_id IS NULL OR status = 'Draft'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_recipe_ingredients_position",
                table: "recipe_ingredients",
                sql: "position BETWEEN 1 AND 100");

            migrationBuilder.AddForeignKey(
                name: "fk_recipes_recipes_revision_of_id",
                table: "recipes",
                column: "revision_of_id",
                principalTable: "recipes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_recipes_recipes_revision_of_id",
                table: "recipes");

            migrationBuilder.DropIndex(
                name: "ix_recipes_revision_of_id",
                table: "recipes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_recipes_revision",
                table: "recipes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_recipe_ingredients_position",
                table: "recipe_ingredients");

            migrationBuilder.DropColumn(
                name: "edited_at",
                table: "recipes");

            migrationBuilder.DropColumn(
                name: "revision_of_id",
                table: "recipes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_recipe_ingredients_position",
                table: "recipe_ingredients",
                sql: "position > 0");
        }
    }
}
