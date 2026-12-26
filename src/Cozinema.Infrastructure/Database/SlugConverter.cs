using Cozinema.Domain.Catalog;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Cozinema.Infrastructure.Database;

internal sealed class SlugConverter() : ValueConverter<Slug, string>(slug => slug.Value, value => Read(value))
{
    // A check constraint guarantees the format.
    private static Slug Read(string value) =>
        Slug.Create(value).Value ?? throw new InvalidOperationException($"Invalid slug in the database: '{value}'.");
}
