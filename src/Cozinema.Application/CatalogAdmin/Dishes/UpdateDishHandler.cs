using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class UpdateDishHandler(IDishRepository dishes, SavedDish saved)
{
    public async Task<Result<AdminDish>> HandleAsync(
        Guid id, uint version, DishInput input, CancellationToken cancellationToken)
    {
        var slug = Rules.ParseSlug(input.Slug, "slug");
        var illustration = Rules.ParseSlug(input.Illustration, "illustration");
        if (!slug.IsSuccess || !illustration.IsSuccess)
        {
            return slug.Error ?? illustration.Error!;
        }

        var dish = await dishes.FindAsync(id, version, cancellationToken);
        if (!dish.IsSuccess)
        {
            return dish.Error;
        }

        var updated = dish.Value.Update(
            slug.Value,
            input.Name,
            input.Category,
            illustration.Value,
            input.SearchTerms,
            await dishes.IsVisibleAsync(id, cancellationToken));
        return updated.IsSuccess ? await saved.SaveAsync(id, cancellationToken) : updated.Error.ToAnswer();
    }
}
