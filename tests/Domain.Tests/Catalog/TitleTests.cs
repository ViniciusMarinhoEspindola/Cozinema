using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class TitleTests
{
    [Fact]
    public void A_title_can_be_both_a_movie_and_an_anime()
    {
        var title = Title.Create(Samples.Slug(), "Boreal", TitleType.Movie, isAnime: true).ShouldSucceed();

        Assert.Equal(TitleType.Movie, title.Type);
        Assert.True(title.IsAnime);
    }

    [Fact]
    public void Year_and_original_name_can_be_empty()
    {
        var title = Title.Create(Samples.Slug(), " Aurora ", TitleType.Series, isAnime: false, originalName: " ")
            .ShouldSucceed();

        Assert.Equal("Aurora", title.Name);
        Assert.Null(title.OriginalName);
        Assert.Null(title.Year);
    }

    [Fact]
    public void Name_is_required() =>
        Title.Create(Samples.Slug(), " ", TitleType.Movie, isAnime: false).ShouldFail("title.name.required");

    [Fact]
    public void Type_is_one_of_the_list() =>
        Title.Create(Samples.Slug(), "Boreal", (TitleType)99, isAnime: false).ShouldFail("title.type.invalid");

    [Fact]
    public void Names_have_a_limit()
    {
        var tooLong = new string('a', Title.MaxNameLength + 1);

        Title.Create(Samples.Slug(), tooLong, TitleType.Movie, isAnime: false).ShouldFail("title.name.too_long");
        Title.Create(Samples.Slug(), "Boreal", TitleType.Movie, isAnime: false, originalName: tooLong)
            .ShouldFail("title.original_name.too_long");
    }

    [Theory]
    [InlineData(Title.MinYear, true)]
    [InlineData(Title.MinYear - 1, false)]
    [InlineData(-1, false)]
    public void Year_is_not_older_than_cinema(int year, bool valid) =>
        Assert.Equal(
            valid,
            Title.Create(Samples.Slug(), "Boreal", TitleType.Movie, isAnime: false, year: year).IsSuccess);

    [Fact]
    public void A_series_has_episodes()
    {
        var series = Samples.Series();

        var episode = series.AddEpisode(season: 5, number: 9).ShouldSucceed();

        Assert.Equal(series.Id, episode.TitleId);
        Assert.Equal((5, 9), (episode.Season, episode.Number));
        Assert.Same(episode, Assert.Single(series.Episodes));
    }

    [Fact]
    public void A_movie_has_no_episodes()
    {
        var movie = Samples.Movie();

        movie.AddEpisode(1, 1).ShouldFail("episode.title_not_series");

        Assert.Empty(movie.Episodes);
    }

    [Theory]
    [InlineData(0, 1, "episode.season.invalid")]
    [InlineData(-1, 1, "episode.season.invalid")]
    [InlineData(1, 0, "episode.number.invalid")]
    public void Season_and_number_are_positive(int season, int number, string error)
    {
        var series = Samples.Series();
        var episode = series.AddEpisode(1, 1).ShouldSucceed();

        series.AddEpisode(season, number).ShouldFail(error);
        series.ChangeEpisode(episode, season, number).ShouldFail(error);

        Assert.Equal((1, 1), (episode.Season, episode.Number));
    }

    [Fact]
    public void An_episode_is_unique_in_the_title()
    {
        var series = Samples.Series();
        series.AddEpisode(5, 9).ShouldSucceed();

        series.AddEpisode(5, 9).ShouldFail("episode.duplicate");
        series.AddEpisode(5, 10).ShouldSucceed();
        series.AddEpisode(6, 9).ShouldSucceed();
    }

    [Fact]
    public void An_episode_changes_to_any_place_that_is_free()
    {
        var series = Samples.Series();
        var episode = series.AddEpisode(5, 9).ShouldSucceed();
        series.AddEpisode(5, 10).ShouldSucceed();

        series.ChangeEpisode(episode, 5, 10).ShouldFail("episode.duplicate");
        series.ChangeEpisode(episode, 5, 9).ShouldSucceed();
        series.ChangeEpisode(episode, 5, 11).ShouldSucceed();

        Assert.Equal((5, 11), (episode.Season, episode.Number));
    }

    [Fact]
    public void An_update_replaces_every_field()
    {
        var title = Title.Create(
            Samples.Slug("aurora"), "Aurora", TitleType.Series, isAnime: true, "Ōrora", 2001).ShouldSucceed();
        var id = title.Id;

        title.Update(Samples.Slug("boreal"), " Boreal ", TitleType.Movie, false, " ", null, isVisible: false)
            .ShouldSucceed();

        Assert.Equal(
            (id, "boreal", "Boreal", TitleType.Movie, false, null, null),
            (title.Id, title.Slug.Value, title.Name, title.Type, title.IsAnime, title.OriginalName, title.Year));
    }

    [Fact]
    public void An_invalid_update_changes_nothing()
    {
        var title = Samples.Series("aurora");

        Update("new", " ").ShouldFail("title.name.required");
        Update("new", "a\0b").ShouldFail("title.name.invalid");
        Update("new", "New", Title.MinYear - 1).ShouldFail("title.year.invalid");

        Assert.Equal(("aurora", "Aurora"), (title.Slug.Value, title.Name));

        Result<Title> Update(string slug, string name, int? year = null) =>
            title.Update(Samples.Slug(slug), name, TitleType.Series, false, null, year, isVisible: false);
    }

    [Fact]
    public void The_slug_is_locked_while_the_title_is_visible()
    {
        var title = Samples.Series("aurora");

        Update("boreal").ShouldFail("title.slug.locked");
        Update("aurora").ShouldSucceed();

        Assert.Equal(("aurora", "New name"), (title.Slug.Value, title.Name));

        Result<Title> Update(string slug) =>
            title.Update(Samples.Slug(slug), "New name", TitleType.Series, false, null, null, isVisible: true);
    }

    [Fact]
    public void A_series_with_episodes_does_not_become_a_movie()
    {
        var series = Samples.Series();
        series.AddEpisode(1, 1).ShouldSucceed();

        series.Update(series.Slug, "Aurora", TitleType.Movie, false, null, null, isVisible: false)
            .ShouldFail("title.type.has_episodes");

        Assert.Equal(TitleType.Series, series.Type);
    }
}
