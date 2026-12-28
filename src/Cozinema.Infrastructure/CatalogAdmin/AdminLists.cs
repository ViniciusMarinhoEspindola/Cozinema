using Cozinema.Application.Common;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal static class AdminLists
{
    /// <summary>Items with the text in the search column, no matter the accents. Without text, all of them.</summary>
    public static IQueryable<T> WhereContains<T>(this IQueryable<T> items, string searchColumn, string? text)
        where T : class
    {
        var wanted = text?.Trim();
        return string.IsNullOrEmpty(wanted)
            ? items
            : items.Where(item => EF.Functions.Like(
                EF.Property<string>(item, searchColumn), SearchFunctions.Pattern(wanted), "\\"));
    }

    public static async Task<PagedList<T>> ToPageAsync<T>(
        this IQueryable<T> items, PageRequest page, CancellationToken cancellationToken)
    {
        var total = await items.CountAsync(cancellationToken);
        var found = await items.Skip(page.Skip).Take(page.PageSize).ToListAsync(cancellationToken);
        return new PagedList<T>(found, page.Page, page.PageSize, total);
    }
}
