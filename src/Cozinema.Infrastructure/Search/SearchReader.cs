using Cozinema.Application.Catalog;
using Cozinema.Application.Common;
using Cozinema.Application.Search;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Infrastructure.Search;

internal sealed class SearchReader(CozinemaDbContext context) : ISearchReader
{
    public async Task<PagedList<FoundDish>> SearchAsync(
        SearchCriteria criteria, PageRequest page, CancellationToken cancellationToken)
    {
        var matches = Match(criteria);
        var total = await matches.Select(match => match.Dish.Id).Distinct().CountAsync(cancellationToken);

        var words = criteria.Text.Words;
        var ranks = matches
            .Select(match => new
            {
                match.Dish.Id,
                Rank = words.Any(word => EF.Functions.Like(
                    EF.Property<string>(match.Dish, "SearchName"), SearchFunctions.Pattern(word), "\\")) ? 0
                    : words.Any(word => EF.Functions.Like(
                        EF.Property<string>(match.Title, "SearchText"), SearchFunctions.Pattern(word), "\\")) ? 1
                    : 2,
            })
            .GroupBy(match => match.Id)
            .Select(group => new { Id = group.Key, Rank = group.Min(match => match.Rank) });

        var dishes = await (
            from dish in context.Dishes.AsNoTracking()
            join rank in ranks on dish.Id equals rank.Id
            orderby rank.Rank, EF.Functions.Collate(dish.Name, Collations.Portuguese), dish.Slug
            select new { dish.Id, dish.Slug, dish.Name, dish.Category, dish.Illustration })
            .Skip(page.Skip).Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var ids = dishes.ConvertAll(dish => dish.Id);
        var appearances = (await matches
            .Where(match => ids.Contains(match.Dish.Id))
            .OrderBy(match => EF.Functions.Collate(match.Title.Name, Collations.Portuguese))
            .ThenBy(match => match.Episode!.Season).ThenBy(match => match.Episode!.Number)
            .ThenBy(match => match.Appearance.Id)
            .Select(match => new
            {
                DishId = match.Dish.Id,
                Found = new FoundAppearance(
                    new TitleSummary(
                        match.Title.Slug.Value,
                        match.Title.Name,
                        match.Title.Type,
                        match.Title.IsAnime,
                        match.Title.Year),
                    match.Episode == null ? null : match.Episode.Season,
                    match.Episode == null ? null : match.Episode.Number),
            })
            .ToListAsync(cancellationToken))
            .ToLookup(match => match.DishId, match => match.Found);

        return new PagedList<FoundDish>(
            [
                // A dish may stop being public between the two queries.
                .. dishes.Where(dish => appearances.Contains(dish.Id)).Select(dish => new FoundDish(
                    dish.Slug.Value,
                    dish.Name,
                    dish.Category,
                    dish.Illustration.Value,
                    appearances[dish.Id].First())),
            ],
            page.Page,
            page.PageSize,
            total);
    }

    /// <summary>Scenes that match everything. Each condition is about the same scene.</summary>
    private IQueryable<SceneMatch> Match(SearchCriteria criteria)
    {
        var matches =
            from appearance in context.Set<Appearance>().AsNoTracking()
            join dish in VisibleDishes.Get(context) on appearance.DishId equals dish.Id
            join title in context.Titles on appearance.TitleId equals title.Id
            join episode in context.Set<Episode>() on appearance.EpisodeId equals episode.Id into episodes
            from episode in episodes.DefaultIfEmpty()
            select new SceneMatch { Appearance = appearance, Dish = dish, Title = title, Episode = episode };

        if (criteria.Text.Season is { } season)
        {
            matches = matches.Where(match => match.Episode!.Season == season);
        }

        if (criteria.Text.Episode is { } number)
        {
            matches = matches.Where(match => match.Episode!.Number == number);
        }

        if (criteria.Type is { } type)
        {
            matches = matches.Where(match => match.Title.Type == type);
        }

        if (criteria.Anime is { } anime)
        {
            matches = matches.Where(match => match.Title.IsAnime == anime);
        }

        if (criteria.Category is { } category)
        {
            matches = matches.Where(match => match.Dish.Category == category);
        }

        foreach (var word in criteria.Text.Words)
        {
            // One query for each place, so each one can use its own index.
            var titles = context.Titles
                .Where(title => EF.Functions.Like(
                    EF.Property<string>(title, "SearchText"), SearchFunctions.Pattern(word), "\\"))
                .Select(title => title.Id);
            var dishes = context.Dishes
                .Where(dish => EF.Functions.Like(
                        EF.Property<string>(dish, "SearchName"), SearchFunctions.Pattern(word), "\\")
                    || EF.Functions.Like(
                        EF.Property<string>(dish, "SearchExtra"), SearchFunctions.Pattern(word), "\\"))
                .Select(dish => dish.Id);
            var cooked =
                from ingredient in context.Ingredients
                where EF.Functions.Like(
                    EF.Property<string>(ingredient, "SearchText"), SearchFunctions.Pattern(word), "\\")
                join item in context.Set<RecipeIngredient>() on ingredient.Id equals item.IngredientId
                join recipe in context.Recipes on item.RecipeId equals recipe.Id
                where recipe.Status == RecipeStatus.Published
                select recipe.DishId;

            matches = matches.Where(match =>
                titles.Contains(match.Title.Id) || dishes.Contains(match.Dish.Id) || cooked.Contains(match.Dish.Id));
        }

        return matches;
    }

    private sealed class SceneMatch
    {
        public required Appearance Appearance { get; init; }

        public required Dish Dish { get; init; }

        public required Title Title { get; init; }

        public required Episode? Episode { get; init; }
    }
}
