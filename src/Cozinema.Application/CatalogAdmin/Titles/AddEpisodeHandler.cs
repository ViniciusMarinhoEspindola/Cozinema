using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class AddEpisodeHandler(ITitleRepository titles, SavedTitle saved)
{
    public async Task<Result<AdminTitle>> HandleAsync(
        Guid titleId, EpisodeInput input, CancellationToken cancellationToken)
    {
        if (await titles.FindAsync(titleId, cancellationToken) is not { } title)
        {
            return Errors.NotFound;
        }

        var added = title.AddEpisode(input.Season, input.Number);
        return added.IsSuccess ? await saved.SaveAsync(titleId, cancellationToken) : added.Error.ToAnswer();
    }
}
