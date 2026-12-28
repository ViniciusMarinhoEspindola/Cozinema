using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Titles;

/// <summary>Titles with their episodes, to be changed. Whoever finds one keeps other edits of it waiting.</summary>
public interface ITitleRepository
{
    Task<Title?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The title, if it still has this version.</summary>
    Task<Result<Title>> FindAsync(Guid id, uint version, CancellationToken cancellationToken);

    /// <summary>The title of the episode, if the episode still has this version.</summary>
    Task<Result<Title>> FindByEpisodeAsync(Guid episodeId, uint version, CancellationToken cancellationToken);

    Task<bool> IsVisibleAsync(Guid id, CancellationToken cancellationToken);

    void Add(Title title);

    void Remove(Title title);

    void Remove(Episode episode);

    /// <summary>Null when everything was saved. Otherwise nothing was.</summary>
    Task<DomainError?> SaveAsync(CancellationToken cancellationToken);
}
