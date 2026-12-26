using Cozinema.Application.Common;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.Catalog;

public sealed record TitleDetails(
    string Slug,
    string Name,
    string? OriginalName,
    TitleType Type,
    bool IsAnime,
    int? Year,
    PagedList<DishSummary> Dishes);

public sealed record DishSummary(string Slug, string Name, DishCategory Category, string Illustration);
