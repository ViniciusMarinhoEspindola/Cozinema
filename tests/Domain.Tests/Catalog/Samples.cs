using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

/// <summary>Valid entities with made-up data.</summary>
internal static class Samples
{
    public static Slug Slug(string value = "sample") => Domain.Catalog.Slug.Create(value).ShouldSucceed();

    public static Title Series(string slug = "aurora") =>
        Title.Create(Slug(slug), "Aurora", TitleType.Series, isAnime: false).ShouldSucceed();

    public static Title Movie() =>
        Title.Create(Slug("boreal"), "Boreal", TitleType.Movie, isAnime: true).ShouldSucceed();

    public static Dish Dish() =>
        Domain.Catalog.Dish.Create(Slug(), "Sample dish", DishCategory.Food, Slug()).ShouldSucceed();
}
