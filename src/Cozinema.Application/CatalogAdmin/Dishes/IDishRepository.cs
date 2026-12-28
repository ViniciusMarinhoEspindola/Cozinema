using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Dishes;

/// <summary>Dishes with their scenes, to be changed. Whoever finds one keeps other edits of it waiting.</summary>
public interface IDishRepository
{
    Task<Dish?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The dish, if it still has this version.</summary>
    Task<Result<Dish>> FindAsync(Guid id, uint version, CancellationToken cancellationToken);

    /// <summary>The dish of the scene, if the scene still has this version.</summary>
    Task<Result<Dish>> FindByAppearanceAsync(Guid appearanceId, uint version, CancellationToken cancellationToken);

    /// <summary>A title with its episodes, only to be used in a scene.</summary>
    Task<Title?> FindTitleAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> IsVisibleAsync(Guid id, CancellationToken cancellationToken);

    void Add(Dish dish);

    /// <summary>The scenes go along.</summary>
    void Remove(Dish dish);

    void Remove(Appearance appearance);

    /// <summary>Null when everything was saved. Otherwise nothing was.</summary>
    Task<DomainError?> SaveAsync(CancellationToken cancellationToken);
}
