using Cozinema.Application.CatalogAdmin;
using Cozinema.Application.CatalogAdmin.Dishes;
using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class DishAdminReader(CozinemaDbContext context) : IDishAdminReader
{
    public Task<PagedList<AdminDishItem>> ListAsync(ListRequest request, CancellationToken cancellationToken) =>
        context.Dishes.AsNoTracking()
            .WhereContains("SearchName", request.Text)
            .OrderBy(dish => EF.Functions.Collate(dish.Name, Collations.Portuguese)).ThenBy(dish => dish.Id)
            .Select(dish => new AdminDishItem(
                dish.Id,
                dish.Slug.Value,
                dish.Name,
                dish.Category,
                VisibleDishes.Get(context).Any(visible => visible.Id == dish.Id)))
            .ToPageAsync(request, cancellationToken);

    public Task<AdminDish?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Dishes.AsNoTracking()
            .Where(dish => dish.Id == id)
            .Select(dish => new AdminDish(
                dish.Id,
                EF.Property<uint>(dish, RowVersion.Property),
                VisibleDishes.Get(context).Any(visible => visible.Id == dish.Id),
                dish.Slug.Value,
                dish.Name,
                dish.Category,
                dish.Illustration.Value,
                dish.SearchTerms,
                (from appearance in dish.Appearances
                 join title in context.Titles on appearance.TitleId equals title.Id
                 join episode in context.Set<Episode>() on appearance.EpisodeId equals episode.Id into episodes
                 from episode in episodes.DefaultIfEmpty()
                 orderby EF.Functions.Collate(title.Name, Collations.Portuguese),
                     episode.Season, episode.Number, appearance.Id
                 select new AdminAppearance(
                     appearance.Id,
                     EF.Property<uint>(appearance, RowVersion.Property),
                     title.Id,
                     title.Name,
                     appearance.EpisodeId,
                     episode == null ? null : episode.Season,
                     episode == null ? null : episode.Number,
                     appearance.Scene,
                     appearance.MediaVersion,
                     appearance.StartsAtSeconds,
                     appearance.TimingStatus,
                     appearance.VerifiedAt))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
}
