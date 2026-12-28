using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class VerifyTimingHandler(IDishRepository dishes, SavedDish saved, TimeProvider clock)
{
    /// <summary>The version proves that the time being verified is the one the person saw.</summary>
    public async Task<Result<AdminDish>> HandleAsync(
        Guid id, uint version, Guid userId, CancellationToken cancellationToken)
    {
        var dish = await dishes.FindByAppearanceAsync(id, version, cancellationToken);
        if (!dish.IsSuccess)
        {
            return dish.Error;
        }

        var verified = dish.Value.Appearances.Single(appearance => appearance.Id == id)
            .VerifyTiming(userId, clock.GetUtcNow());
        return verified.IsSuccess
            ? await saved.SaveAsync(dish.Value.Id, cancellationToken)
            : verified.Error.ToAnswer();
    }
}
