using Cozinema.Domain;

namespace Cozinema.Application.CatalogAdmin.Titles;

public sealed class UpdateTitleHandler(ITitleRepository titles, SavedTitle saved)
{
    public async Task<Result<AdminTitle>> HandleAsync(
        Guid id, uint version, TitleInput input, CancellationToken cancellationToken)
    {
        var slug = Rules.ParseSlug(input.Slug, "slug");
        if (!slug.IsSuccess)
        {
            return slug.Error;
        }

        var title = await titles.FindAsync(id, version, cancellationToken);
        if (!title.IsSuccess)
        {
            return title.Error;
        }

        var updated = title.Value.Update(
            slug.Value,
            input.Name,
            input.Type,
            input.IsAnime,
            input.OriginalName,
            input.Year,
            await titles.IsVisibleAsync(id, cancellationToken));
        return updated.IsSuccess ? await saved.SaveAsync(id, cancellationToken) : updated.Error.ToAnswer();
    }
}
