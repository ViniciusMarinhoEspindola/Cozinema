using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class UpdateAppearanceHandler(IDishRepository dishes, SavedDish saved)
{
    public async Task<Result<AdminDish>> HandleAsync(
        Guid id, uint version, AppearanceInput input, CancellationToken cancellationToken)
    {
        var dish = await dishes.FindByAppearanceAsync(id, version, cancellationToken);
        if (!dish.IsSuccess)
        {
            return dish.Error;
        }

        var place = await ScenePlace.FindAsync(dishes, input, cancellationToken);
        if (!place.IsSuccess)
        {
            return place.Error;
        }

        var appearance = dish.Value.Appearances.Single(appearance => appearance.Id == id);
        var changed = dish.Value.ChangeAppearance(
            appearance, place.Value.Title, place.Value.Episode, input.Scene, input.MediaVersion, input.StartsAtSeconds);
        return changed.IsSuccess
            ? await saved.SaveAsync(dish.Value.Id, cancellationToken)
            : changed.Error.ToAnswer();
    }
}
