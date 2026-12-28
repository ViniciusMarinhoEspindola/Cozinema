using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Dishes;

/// <summary>Title and episode of a scene, from the ids that were received.</summary>
internal sealed record ScenePlace(Title Title, Episode? Episode)
{
    public static async Task<Result<ScenePlace>> FindAsync(
        IDishRepository dishes, AppearanceInput input, CancellationToken cancellationToken)
    {
        if (await dishes.FindTitleAsync(input.TitleId, cancellationToken) is not { } title)
        {
            return Rules.Invalid("titleId", "The title does not exist.");
        }

        var episode = title.Episodes.SingleOrDefault(episode => episode.Id == input.EpisodeId);
        return input.EpisodeId is not null && episode is null
            ? Rules.Invalid("episodeId", "The title does not have this episode.")
            : new ScenePlace(title, episode);
    }
}
