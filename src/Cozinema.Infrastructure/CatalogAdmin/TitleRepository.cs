using Cozinema.Application.CatalogAdmin.Titles;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.CatalogAdmin;

internal sealed class TitleRepository(CozinemaDbContext context) : ITitleRepository
{
    public async Task<Title?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await context.LockAsync($"SELECT 1 FROM titles WHERE id = {id} FOR UPDATE", cancellationToken);
        return await context.Titles.Include(title => title.Episodes)
            .SingleOrDefaultAsync(title => title.Id == id, cancellationToken);
    }

    public async Task<Result<Title>> FindAsync(Guid id, uint version, CancellationToken cancellationToken) =>
        context.Expect(await FindAsync(id, cancellationToken), version);

    public async Task<Result<Title>> FindByEpisodeAsync(
        Guid episodeId, uint version, CancellationToken cancellationToken)
    {
        await context.LockAsync(
            $"SELECT 1 FROM titles WHERE id = (SELECT title_id FROM episodes WHERE id = {episodeId}) FOR UPDATE",
            cancellationToken);
        var title = await context.Titles.Include(title => title.Episodes)
            .SingleOrDefaultAsync(
                title => title.Episodes.Any(episode => episode.Id == episodeId), cancellationToken);
        var episode = context.Expect(title?.Episodes.Single(episode => episode.Id == episodeId), version);
        return episode.IsSuccess ? title! : episode.Error;
    }

    public Task<bool> IsVisibleAsync(Guid id, CancellationToken cancellationToken) =>
        VisibleDishes.Get(context)
            .AnyAsync(dish => dish.Appearances.Any(appearance => appearance.TitleId == id), cancellationToken);

    public void Add(Title title) => context.Titles.Add(title);

    public void Remove(Title title) => context.Titles.Remove(title);

    public void Remove(Episode episode) => context.Remove(episode);

    public Task<DomainError?> SaveAsync(CancellationToken cancellationToken) =>
        context.TrySaveAsync(cancellationToken);
}
