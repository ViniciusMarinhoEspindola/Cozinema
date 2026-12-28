using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Accounts;

internal sealed class AccountReader(CozinemaDbContext context) : IAccountReader
{
    public Task<Role?> FindRoleAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => (Role?)user.Role)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<AccountDetails?> FindAccountAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new AccountDetails(user.DisplayName, user.Email, user.Role))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<AccountExport?> ExportAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new AccountExport(
                user.Id,
                user.GoogleSubject,
                user.Email,
                user.DisplayName,
                user.Role,
                user.CreatedAt,
                (from appearance in context.Set<Appearance>()
                 where appearance.VerifiedBy == user.Id
                 join dish in context.Dishes on appearance.DishId equals dish.Id
                 join title in context.Titles on appearance.TitleId equals title.Id
                 join episode in context.Set<Episode>() on appearance.EpisodeId equals episode.Id into episodes
                 from episode in episodes.DefaultIfEmpty()
                 orderby appearance.VerifiedAt, appearance.Id
                 select new VerifiedTiming(
                     dish.Name,
                     title.Name,
                     episode == null ? null : episode.Season,
                     episode == null ? null : episode.Number,
                     appearance.MediaVersion!,
                     appearance.StartsAtSeconds!.Value,
                     appearance.VerifiedAt!.Value))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
}
