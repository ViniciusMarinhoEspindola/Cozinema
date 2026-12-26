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
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void Season_and_number_are_positive(int season, int number) =>
        Samples.Series().AddEpisode(season, number).ShouldFail("episode.number.invalid");

    [Fact]
    public void An_episode_is_unique_in_the_title()
    {
        var series = Samples.Series();
        series.AddEpisode(5, 9).ShouldSucceed();

        series.AddEpisode(5, 9).ShouldFail("episode.duplicate");
        series.AddEpisode(5, 10).ShouldSucceed();
        series.AddEpisode(6, 9).ShouldSucceed();
    }
}
