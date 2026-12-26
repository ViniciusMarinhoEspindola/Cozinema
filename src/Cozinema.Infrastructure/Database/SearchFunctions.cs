using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database;

/// <summary>Search functions created by a migration. They run only in the database.</summary>
internal static class SearchFunctions
{
    /// <summary>Lowercase and without accents, the same way as the search columns.</summary>
    public static string Normalize(string value) => throw new NotSupportedException();

    /// <summary>LIKE pattern for a word anywhere in the text. What is special in LIKE becomes plain text.</summary>
    public static string Pattern(string word) => throw new NotSupportedException();

    public static void Map(ModelBuilder modelBuilder)
    {
        // The migration names the schema. Here it would differ from the snapshot, which leaves "public" out.
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.HasDbFunction(() => Normalize("")).HasName("search_normalize").HasSchema("public");
        modelBuilder.HasDbFunction(() => Pattern("")).HasName("search_pattern").HasSchema("public");
    }

    /// <summary>Column that the database keeps up to date from <paramref name="sql"/>.</summary>
    public static void HasSearchColumn<T>(this EntityTypeBuilder<T> builder, string name, string sql)
        where T : class
    {
        builder.Property<string>(name).IsRequired()
            .HasComputedColumnSql($"public.search_normalize({sql})", stored: true);
        builder.HasIndex(name).HasMethod("gin").HasOperators("gin_trgm_ops");
    }
}
