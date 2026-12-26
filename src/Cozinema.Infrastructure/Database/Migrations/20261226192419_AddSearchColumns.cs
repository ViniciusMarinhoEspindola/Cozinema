using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cozinema.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:public.pg_trgm", ",,")
                .Annotation("Npgsql:PostgresExtension:public.unaccent", ",,");

            // Every name has its schema, because pg_dump restores with an empty search_path.
            // IMMUTABLE is a promise: a change in the dictionary of unaccent needs new columns.
            migrationBuilder.Sql("""
                CREATE FUNCTION public.search_normalize(value text) RETURNS text
                    LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
                    RETURN public.unaccent('public.unaccent'::regdictionary, lower(value));

                CREATE FUNCTION public.search_pattern(word text) RETURNS text
                    LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
                    RETURN '%' || replace(replace(replace(
                        public.search_normalize(word), '\', '\\'), '%', '\%'), '_', '\_') || '%';
                """);

            migrationBuilder.AddColumn<string>(
                name: "search_text",
                table: "titles",
                type: "text",
                nullable: false,
                computedColumnSql: "public.search_normalize(name || ' ' || coalesce(original_name, ''))",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "search_text",
                table: "ingredients",
                type: "text",
                nullable: false,
                computedColumnSql: "public.search_normalize(name)",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "search_extra",
                table: "dishes",
                type: "text",
                nullable: false,
                computedColumnSql: "public.search_normalize(coalesce(search_terms, ''))",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "search_name",
                table: "dishes",
                type: "text",
                nullable: false,
                computedColumnSql: "public.search_normalize(name)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "ix_titles_search_text",
                table: "titles",
                column: "search_text")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_ingredients_search_text",
                table: "ingredients",
                column: "search_text")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_dishes_search_extra",
                table: "dishes",
                column: "search_extra")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_dishes_search_name",
                table: "dishes",
                column: "search_name")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_titles_search_text",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "ix_ingredients_search_text",
                table: "ingredients");

            migrationBuilder.DropIndex(
                name: "ix_dishes_search_extra",
                table: "dishes");

            migrationBuilder.DropIndex(
                name: "ix_dishes_search_name",
                table: "dishes");

            migrationBuilder.DropColumn(
                name: "search_text",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "search_text",
                table: "ingredients");

            migrationBuilder.DropColumn(
                name: "search_extra",
                table: "dishes");

            migrationBuilder.DropColumn(
                name: "search_name",
                table: "dishes");

            migrationBuilder.Sql("""
                DROP FUNCTION public.search_pattern(text);
                DROP FUNCTION public.search_normalize(text);
                """);

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:public.pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:public.unaccent", ",,");
        }
    }
}
