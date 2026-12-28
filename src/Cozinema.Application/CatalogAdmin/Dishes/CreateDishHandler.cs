using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Dishes;

public sealed class CreateDishHandler(IDishRepository dishes, SavedDish saved)
{
    public async Task<Result<AdminDish>> HandleAsync(DishInput input, CancellationToken cancellationToken)
    {
        var slug = Rules.ParseSlug(input.Slug, "slug");
        var illustration = Rules.ParseSlug(input.Illustration, "illustration");
        if (!slug.IsSuccess || !illustration.IsSuccess)
        {
            return slug.Error ?? illustration.Error!;
        }

        var dish = Dish.Create(slug.Value, input.Name, input.Category, illustration.Value, input.SearchTerms);
        if (!dish.IsSuccess)
        {
            return dish.Error.ToAnswer();
        }

        dishes.Add(dish.Value);
        return await saved.SaveAsync(dish.Value.Id, cancellationToken);
    }
}
