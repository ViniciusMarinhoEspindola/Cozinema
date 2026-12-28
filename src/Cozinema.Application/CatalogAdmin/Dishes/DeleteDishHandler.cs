using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class DeleteDishHandler(IDishRepository dishes)
{
    /// <summary>Null when it was deleted, along with its scenes.</summary>
    public async Task<DomainError?> HandleAsync(Guid id, uint version, CancellationToken cancellationToken)
    {
        var dish = await dishes.FindAsync(id, version, cancellationToken);
        if (!dish.IsSuccess)
        {
            return dish.Error;
        }

        // The database refuses it if there is a recipe, even one that nobody sees.
        dishes.Remove(dish.Value);
        return await dishes.SaveAsync(cancellationToken);
    }
}
