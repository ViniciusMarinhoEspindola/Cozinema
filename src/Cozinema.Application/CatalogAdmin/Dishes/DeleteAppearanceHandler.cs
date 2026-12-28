using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class DeleteAppearanceHandler(IDishRepository dishes)
{
    /// <summary>Null when it was deleted. Without its last scene, a dish would leave the site.</summary>
    public async Task<DomainError?> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var dish = await dishes.FindByAppearanceAsync(id, version, cancellationToken);
        if (!dish.IsSuccess)
        {
            return dish.Error;
        }

        if (dish.Value.Appearances.Count == 1 && await dishes.IsVisibleAsync(dish.Value.Id, cancellationToken))
        {
            return Errors.InUse;
        }

        dishes.Remove(dish.Value.Appearances.Single(appearance => appearance.Id == id));
        return await dishes.SaveAsync(cancellationToken);
    }
}
