using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class DeleteEpisodeHandler(ITitleRepository titles)
{
    /// <summary>Null when it was deleted.</summary>
    public async Task<DomainError?> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var title = await titles.FindByEpisodeAsync(id, version, cancellationToken);
        if (!title.IsSuccess)
        {
            return title.Error;
        }

        // The database refuses it if there is a scene.
        titles.Remove(title.Value.Episodes.Single(episode => episode.Id == id));
        return await titles.SaveAsync(cancellationToken);
    }
}
