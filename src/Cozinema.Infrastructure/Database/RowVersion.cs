using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database;

/// <summary>PostgreSQL already marks each row with the transaction that last changed it, in a hidden column.</summary>
internal static class RowVersion
{
    /// <summary>Name for <c>EF.Property</c>, in the queries that send the version along with the data.</summary>
    public const string Property = "Version";

    private const string Column = "xmin";

    /// <summary>Saving or deleting fails when the row changed after it was read.</summary>
    public static void HasVersion<T>(this EntityTypeBuilder<T> builder)
        where T : class =>
        builder.Property<uint>(Property).HasColumnName(Column).HasColumnType("xid").IsRowVersion();

    public static uint VersionOf(this CozinemaDbContext context, object entity) =>
        (uint)context.Entry(entity).Property(Property).CurrentValue!;
}
