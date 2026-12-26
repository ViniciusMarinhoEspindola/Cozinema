using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cozinema.Infrastructure.Database;

/// <summary>Check constraints that repeat across tables. Every name follows ck_table_rule.</summary>
internal static class Checks
{
    public static void HasCheck<T>(this TableBuilder<T> table, string rule, string sql)
        where T : class =>
        table.HasCheckConstraint($"ck_{table.Name}_{rule}", sql);

    public static void HasSlugCheck<T>(this TableBuilder<T> table, string column)
        where T : class =>
        table.HasCheck(column, $"{column} ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");

    public static void HasNotBlankCheck<T>(this TableBuilder<T> table, string column)
        where T : class =>
        table.HasCheck(column, $"btrim({column}) <> ''");

    public static void HasEnumCheck<T, TEnum>(this TableBuilder<T> table, string column)
        where T : class
        where TEnum : struct, Enum =>
        table.HasCheck(column, $"{column} IN ({Names<TEnum>()})");

    public static string Names<TEnum>()
        where TEnum : struct, Enum =>
        string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
}
