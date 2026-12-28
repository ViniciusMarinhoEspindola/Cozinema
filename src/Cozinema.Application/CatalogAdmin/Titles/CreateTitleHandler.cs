using Cozinema.Domain;
using Cozinema.Domain.Catalog;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class CreateTitleHandler(ITitleRepository titles, SavedTitle saved)
{
    public async Task<Result<AdminTitle>> HandleAsync(TitleInput input, CancellationToken cancellationToken)
    {
        var slug = Rules.ParseSlug(input.Slug, "slug");
        if (!slug.IsSuccess)
        {
            return slug.Error;
        }

        var title = Title.Create(
            slug.Value, input.Name, input.Type, input.IsAnime, input.OriginalName, input.Year);
        if (!title.IsSuccess)
        {
            return title.Error.ToAnswer();
        }

        titles.Add(title.Value);
        return await saved.SaveAsync(title.Value.Id, cancellationToken);
    }
}
