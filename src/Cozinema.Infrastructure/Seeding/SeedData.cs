using System.Text.Json;
using System.Text.Json.Serialization;
using Cozinema.Domain.Catalog;

namespace Cozinema.Infrastructure.Seeding;

/// <summary>Content of a seed file. A missing or unknown field is an error, never a silent default.</summary>
internal sealed record SeedData
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
    };

    public required IReadOnlyList<SeedTitle> Titles { get; init; }

    public required IReadOnlyList<SeedIngredient> Ingredients { get; init; }

    public required IReadOnlyList<SeedDish> Dishes { get; init; }

    /// <summary>Dishes for development and demonstration.</summary>
    public static SeedData ForDevelopment()
    {
        using var stream = typeof(SeedData).Assembly.GetManifestResourceStream("Cozinema.Seed.Development.json")
            ?? throw new InvalidOperationException("The seed file is not in the assembly.");
        return Parse(stream);
    }

    public static SeedData Parse(Stream json) =>
        JsonSerializer.Deserialize<SeedData>(json, Options)
        ?? throw new InvalidOperationException("The seed file is empty.");
}

internal sealed record SeedTitle
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public string? OriginalName { get; init; }

    public required TitleType Type { get; init; }

    public required bool IsAnime { get; init; }

    public int? Year { get; init; }
}

internal sealed record SeedIngredient
{
    public required string Name { get; init; }

    public required IReadOnlyList<Allergen> Allergens { get; init; }

    public required bool Reviewed { get; init; }
}

internal sealed record SeedDish
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required DishCategory Category { get; init; }

    public required string Illustration { get; init; }

    public string? SearchTerms { get; init; }

    public required IReadOnlyList<SeedAppearance> Appearances { get; init; }

    public required IReadOnlyList<SeedRecipe> Recipes { get; init; }
}

/// <summary>It has no time on purpose: a time is only filled in after someone checks it.</summary>
internal sealed record SeedAppearance
{
    public required string Title { get; init; }

    public int? Season { get; init; }

    public int? Episode { get; init; }

    public string? Scene { get; init; }
}

internal sealed record SeedRecipe
{
    public required string Name { get; init; }

    public string? Description { get; init; }

    public required int Servings { get; init; }

    public required int Minutes { get; init; }

    public required Difficulty Difficulty { get; init; }

    public required bool ContainsAlcohol { get; init; }

    public required IReadOnlyList<SeedRecipeIngredient> Ingredients { get; init; }

    public required IReadOnlyList<SeedStep> Steps { get; init; }
}

internal sealed record SeedRecipeIngredient
{
    public required string Name { get; init; }

    public decimal? Quantity { get; init; }

    public Unit? Unit { get; init; }

    public string? Note { get; init; }

    public string? Substitute { get; init; }
}

internal sealed record SeedStep
{
    public required string Text { get; init; }

    public int? TimerSeconds { get; init; }
}
