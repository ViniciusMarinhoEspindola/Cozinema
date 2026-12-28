using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class UpdateEpisodeHandler(ITitleRepository titles, SavedTitle saved)
{
    public async Task<Result<AdminTitle>> HandleAsync(
        Guid id, uint version, EpisodeInput input, CancellationToken cancellationToken)
    {
        var title = await titles.FindByEpisodeAsync(id, version, cancellationToken);
        if (!title.IsSuccess)
        {
            return title.Error;
        }

        var episode = title.Value.Episodes.Single(episode => episode.Id == id);
        var changed = title.Value.ChangeEpisode(episode, input.Season, input.Number);
        return changed.IsSuccess
            ? await saved.SaveAsync(title.Value.Id, cancellationToken)
            : changed.Error.ToAnswer();
    }
}
