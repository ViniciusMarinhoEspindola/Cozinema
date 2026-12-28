using Cozinema.Application.Common;
using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class AddAppearanceHandler(IDishRepository dishes, SavedDish saved)
{
    public async Task<Result<AdminDish>> HandleAsync(
        Guid dishId, AppearanceInput input, CancellationToken cancellationToken)
    {
        if (await dishes.FindAsync(dishId, cancellationToken) is not { } dish)
        {
            return Errors.NotFound;
        }

        var place = await ScenePlace.FindAsync(dishes, input, cancellationToken);
        if (!place.IsSuccess)
        {
            return place.Error;
        }

        var added = dish.AddAppearance(
            place.Value.Title, place.Value.Episode, input.Scene, input.MediaVersion, input.StartsAtSeconds);
        return added.IsSuccess ? await saved.SaveAsync(dishId, cancellationToken) : added.Error.ToAnswer();
    }
}
