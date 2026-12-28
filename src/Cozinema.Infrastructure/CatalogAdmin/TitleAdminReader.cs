using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Titles;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class TitleAdminReader(CozinemaDbContext context) : ITitleAdminReader
{
    public Task<PagedList<AdminTitleItem>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        context.Titles.AsNoTracking()
            .WhereContains("SearchText", request.Text)
            .OrderBy(title => EF.Functions.Collate(title.Name, Collations.Portuguese)).ThenBy(title => title.Id)
            .Select(title => new AdminTitleItem(
                title.Id, title.Slug.Value, title.Name, title.Type, title.IsAnime, title.Year))
            .ToPageAsync(request, cancellationToken);

    public Task<AdminTitle?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Titles.AsNoTracking()
            .Where(title => title.Id == id)
            .Select(title => new AdminTitle(
                title.Id,
                EF.Property<uint>(title, RowVersion.Property),
                VisibleDishes.Get(context).Any(dish =>
                    dish.Appearances.Any(appearance => appearance.TitleId == title.Id)),
                title.Slug.Value,
                title.Name,
                title.OriginalName,
                title.Type,
                title.IsAnime,
                title.Year,
                title.Episodes
                    .OrderBy(episode => episode.Season).ThenBy(episode => episode.Number)
                    .Select(episode => new AdminEpisode(
                        episode.Id,
                        EF.Property<uint>(episode, RowVersion.Property),
                        episode.Season,
                        episode.Number))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
}
