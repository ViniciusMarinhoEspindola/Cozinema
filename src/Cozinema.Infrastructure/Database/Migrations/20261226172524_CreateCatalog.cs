using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class CreateCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dishes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    illustration = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    search_terms = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dishes", x => x.id);
                    table.CheckConstraint("ck_dishes_category", "category IN ('Food', 'Drink')");
                    table.CheckConstraint("ck_dishes_illustration", "illustration ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                    table.CheckConstraint("ck_dishes_name", "btrim(name) <> ''");
                    table.CheckConstraint("ck_dishes_slug", "slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                });

            migrationBuilder.CreateTable(
                name: "ingredients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    allergens = table.Column<string[]>(type: "text[]", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ingredients", x => x.id);
                    table.CheckConstraint("ck_ingredients_allergens", "allergens <@ ARRAY['Cereals', 'Crustaceans', 'Eggs', 'Fish', 'Peanuts', 'Soy', 'Milk', 'Almonds', 'Hazelnuts', 'CashewNuts', 'BrazilNuts', 'Macadamias', 'Walnuts', 'Pecans', 'Pistachios', 'PineNuts', 'Chestnuts']::text[]");
                    table.CheckConstraint("ck_ingredients_name", "btrim(name) <> ''");
                });

            migrationBuilder.CreateTable(
                name: "titles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    original_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    type = table.Column<string>(type: "text", nullable: false),
                    is_anime = table.Column<bool>(type: "boolean", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_titles", x => x.id);
                    table.CheckConstraint("ck_titles_name", "btrim(name) <> ''");
                    table.CheckConstraint("ck_titles_slug", "slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                    table.CheckConstraint("ck_titles_type", "type IN ('Movie', 'Series')");
                    table.CheckConstraint("ck_titles_year", "year >= 1888");
                });

            migrationBuilder.CreateTable(
                name: "recipes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    dish_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    servings = table.Column<int>(type: "integer", nullable: false),
                    minutes = table.Column<int>(type: "integer", nullable: false),
                    difficulty = table.Column<string>(type: "text", nullable: false),
                    contains_alcohol = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recipes", x => x.id);
                    table.CheckConstraint("ck_recipes_difficulty", "difficulty IN ('Easy', 'Medium', 'Hard')");
                    table.CheckConstraint("ck_recipes_minutes", "minutes > 0");
                    table.CheckConstraint("ck_recipes_name", "btrim(name) <> ''");
                    table.CheckConstraint("ck_recipes_servings", "servings > 0");
                    table.CheckConstraint("ck_recipes_status", "status IN ('Draft', 'Pending', 'Published', 'Rejected', 'Archived')");
                    table.ForeignKey(
                        name: "fk_recipes_dishes_dish_id",
                        column: x => x.dish_id,
                        principalTable: "dishes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "episodes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<Guid>(type: "uuid", nullable: false),
                    season = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_episodes", x => x.id);
                    table.UniqueConstraint("ak_episodes_id_title_id", x => new { x.id, x.title_id });
                    table.CheckConstraint("ck_episodes_number", "number > 0");
                    table.CheckConstraint("ck_episodes_season", "season > 0");
                    table.ForeignKey(
                        name: "fk_episodes_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "recipe_ingredients",
                columns: table => new
                {
                    recipe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    ingredient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(9,3)", precision: 9, scale: 3, nullable: true),
                    unit = table.Column<string>(type: "text", nullable: true),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    substitute = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recipe_ingredients", x => new { x.recipe_id, x.position });
                    table.CheckConstraint("ck_recipe_ingredients_position", "position > 0");
                    table.CheckConstraint("ck_recipe_ingredients_quantity", "quantity > 0");
                    table.CheckConstraint("ck_recipe_ingredients_unit", "unit IN ('Gram', 'Milliliter', 'Liter', 'Teaspoon', 'Tablespoon', 'Cup', 'Glass', 'Shot', 'Drop', 'Handful', 'Slice', 'Clove', 'Stalk', 'Sprig', 'Leaf', 'Sheet', 'Package', 'Can')");
                    table.CheckConstraint("ck_recipe_ingredients_unit_quantity", "unit IS NULL OR quantity IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_recipe_ingredients_ingredients_ingredient_id",
                        column: x => x.ingredient_id,
                        principalTable: "ingredients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recipe_ingredients_recipes_recipe_id",
                        column: x => x.recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recipe_steps",
                columns: table => new
                {
                    recipe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    timer_seconds = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recipe_steps", x => new { x.recipe_id, x.position });
                    table.CheckConstraint("ck_recipe_steps_position", "position BETWEEN 1 AND 30");
                    table.CheckConstraint("ck_recipe_steps_text", "btrim(text) <> ''");
                    table.CheckConstraint("ck_recipe_steps_timer_seconds", "timer_seconds > 0");
                    table.ForeignKey(
                        name: "fk_recipe_steps_recipes_recipe_id",
                        column: x => x.recipe_id,
                        principalTable: "recipes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "appearances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    dish_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title_id = table.Column<Guid>(type: "uuid", nullable: false),
                    episode_id = table.Column<Guid>(type: "uuid", nullable: true),
                    scene = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    media_version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    starts_at_seconds = table.Column<int>(type: "integer", nullable: true),
                    timing_status = table.Column<string>(type: "text", nullable: false),
                    verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_appearances", x => x.id);
                    table.CheckConstraint("ck_appearances_starts_at_seconds", "starts_at_seconds >= 0");
                    table.CheckConstraint("ck_appearances_timing_status", "timing_status IN ('Unverified', 'Verified')");
                    table.CheckConstraint("ck_appearances_verified", "CASE WHEN timing_status = 'Verified' THEN starts_at_seconds IS NOT NULL AND verified_at IS NOT NULL ELSE verified_at IS NULL END");
                    table.ForeignKey(
                        name: "fk_appearances_dishes_dish_id",
                        column: x => x.dish_id,
                        principalTable: "dishes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appearances_episodes_episode_id_title_id",
                        columns: x => new { x.episode_id, x.title_id },
                        principalTable: "episodes",
                        principalColumns: new[] { "id", "title_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appearances_titles_title_id",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_appearances_dish_id",
                table: "appearances",
                column: "dish_id");

            migrationBuilder.CreateIndex(
                name: "ix_appearances_episode_id_title_id",
                table: "appearances",
                columns: new[] { "episode_id", "title_id" });

            migrationBuilder.CreateIndex(
                name: "ix_appearances_title_id",
                table: "appearances",
                column: "title_id");

            migrationBuilder.CreateIndex(
                name: "ix_dishes_slug",
                table: "dishes",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_episodes_title_id_season_number",
                table: "episodes",
                columns: new[] { "title_id", "season", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ingredients_name",
                table: "ingredients",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_recipe_ingredients_ingredient_id",
                table: "recipe_ingredients",
                column: "ingredient_id");

            migrationBuilder.CreateIndex(
                name: "ix_recipes_dish_id",
                table: "recipes",
                column: "dish_id");

            migrationBuilder.CreateIndex(
                name: "ix_titles_slug",
                table: "titles",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appearances");

            migrationBuilder.DropTable(
                name: "recipe_ingredients");

            migrationBuilder.DropTable(
                name: "recipe_steps");

            migrationBuilder.DropTable(
                name: "episodes");

            migrationBuilder.DropTable(
                name: "ingredients");

            migrationBuilder.DropTable(
                name: "recipes");

            migrationBuilder.DropTable(
                name: "titles");

            migrationBuilder.DropTable(
                name: "dishes");
        }
    }
}
