using Cozinema.Application.Catalog;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Catalog;

internal sealed class CatalogReader(CozinemaDbContext context) : ICatalogReader
{
    public async Task<TitleDetails?> FindTitleAsync(
        Slug slug, PageRequest page, CancellationToken cancellationToken)
    {
        var title = await context.Titles.AsNoTracking()
            .Where(title => title.Slug == slug)
            .Select(title => new
            {
                title.Id,
                title.Slug,
                title.Name,
                title.OriginalName,
                title.Type,
                title.IsAnime,
                title.Year,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (title is null)
        {
            return null;
        }

        var dishes = VisibleDishes.Get(context)
            .Where(dish => dish.Appearances.Any(appearance => appearance.TitleId == title.Id));
        var total = await dishes.CountAsync(cancellationToken);
        if (total == 0)
        {
            return null;
        }

        var items = await dishes
            .OrderBy(dish => EF.Functions.Collate(dish.Name, Collations.Portuguese)).ThenBy(dish => dish.Slug)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(dish => new DishSummary(dish.Slug.Value, dish.Name, dish.Category, dish.Illustration.Value))
            .ToListAsync(cancellationToken);

        return new TitleDetails(
            title.Slug.Value,
            title.Name,
            title.OriginalName,
            title.Type,
            title.IsAnime,
            title.Year,
            new PagedList<DishSummary>(items, page.Page, page.PageSize, total));
    }
}
