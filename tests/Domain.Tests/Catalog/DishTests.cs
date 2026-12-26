using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class DishTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Fact]
    public void Name_is_required_and_has_a_limit()
    {
        Create(" ").ShouldFail("dish.name.required");
        Create(new string('a', Dish.MaxNameLength + 1)).ShouldFail("dish.name.too_long");

        static Result<Dish> Create(string name) =>
            Dish.Create(Samples.Slug(), name, DishCategory.Food, Samples.Slug());
    }

    [Fact]
    public void Search_terms_have_a_limit() =>
        Dish.Create(
                Samples.Slug(),
                "Sample",
                DishCategory.Drink,
                Samples.Slug(),
                new string('a', Dish.MaxSearchTermsLength + 1))
            .ShouldFail("dish.search_terms.too_long");

    [Fact]
    public void A_dish_can_appear_in_more_than_one_title()
    {
        var dish = Samples.Dish();
        var series = Samples.Series();
        var episode = series.AddEpisode(5, 9).ShouldSucceed();
        var movie = Samples.Movie();

        dish.AddAppearance(series, episode, " A scene. ").ShouldSucceed();
        dish.AddAppearance(movie).ShouldSucceed();

        Assert.Collection(
            dish.Appearances,
            first => Assert.Equal(
                (dish.Id, series.Id, episode.Id, "A scene."),
                (first.DishId, first.TitleId, first.EpisodeId, first.Scene)),
            second => Assert.Equal((movie.Id, null, null), (second.TitleId, second.EpisodeId, second.Scene)));
    }

    [Fact]
    public void An_unconfirmed_episode_can_stay_empty() =>
        Assert.Null(Samples.Dish().AddAppearance(Samples.Series()).ShouldSucceed().EpisodeId);

    [Fact]
    public void The_episode_belongs_to_the_same_title()
    {
        var dish = Samples.Dish();
        var episode = Samples.Series("other").AddEpisode(1, 1).ShouldSucceed();

        dish.AddAppearance(Samples.Series(), episode).ShouldFail("appearance.episode_from_another_title");
        dish.AddAppearance(Samples.Movie(), episode).ShouldFail("appearance.episode_from_another_title");

        Assert.Empty(dish.Appearances);
    }

    [Fact]
    public void Appearance_texts_have_a_limit()
    {
        var dish = Samples.Dish();

        dish.AddAppearance(Samples.Movie(), scene: new string('a', Appearance.MaxSceneLength + 1))
            .ShouldFail("appearance.scene.too_long");
        dish.AddAppearance(Samples.Movie(), mediaVersion: new string('a', Appearance.MaxMediaVersionLength + 1))
            .ShouldFail("appearance.media_version.too_long");
    }

    [Fact]
    public void A_new_appearance_has_no_time_and_is_unverified()
    {
        var appearance = NewAppearance();

        Assert.Null(appearance.StartsAtSeconds);
        Assert.Equal(TimingStatus.Unverified, appearance.TimingStatus);
        Assert.Null(appearance.VerifiedAt);
    }

    [Fact]
    public void Timing_is_verified_only_when_there_is_a_time()
    {
        var appearance = NewAppearance();

        appearance.VerifyTiming(Now).ShouldFail("appearance.start.required");
        Assert.Equal(TimingStatus.Unverified, appearance.TimingStatus);

        appearance.SetStart(0).ShouldSucceed();
        appearance.VerifyTiming(Now).ShouldSucceed();
        Assert.Equal((TimingStatus.Verified, Now), (appearance.TimingStatus, appearance.VerifiedAt));
    }

    [Fact]
    public void Verification_time_is_kept_in_utc()
    {
        var appearance = NewAppearance();
        appearance.SetStart(60).ShouldSucceed();

        appearance.VerifyTiming(Now.ToOffset(TimeSpan.FromHours(-3))).ShouldSucceed();

        Assert.Equal((Now, TimeSpan.Zero), (appearance.VerifiedAt!.Value, appearance.VerifiedAt.Value.Offset));
    }

    [Fact]
    public void Changing_the_time_removes_the_verification()
    {
        var appearance = NewAppearance();
        appearance.SetStart(60).ShouldSucceed();
        appearance.VerifyTiming(Now).ShouldSucceed();

        appearance.SetStart(90).ShouldSucceed();

        Assert.Equal((90, TimingStatus.Unverified, null), (appearance.StartsAtSeconds, appearance.TimingStatus, appearance.VerifiedAt));
    }

    [Fact]
    public void A_rejected_time_keeps_the_verified_one()
    {
        var appearance = NewAppearance();
        appearance.SetStart(60).ShouldSucceed();
        appearance.VerifyTiming(Now).ShouldSucceed();

        appearance.SetStart(-1).ShouldFail("appearance.start.invalid");

        Assert.Equal((60, TimingStatus.Verified), (appearance.StartsAtSeconds, appearance.TimingStatus));
    }

    private static Appearance NewAppearance() => Samples.Dish().AddAppearance(Samples.Movie()).ShouldSucceed();
}
