using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class DishTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private static readonly Guid Verifier = Guid.NewGuid();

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
    public void The_same_scene_is_not_added_twice()
    {
        var dish = Samples.Dish();
        var movie = Samples.Movie();
        dish.AddAppearance(movie, null, "A scene.", "Blu-ray", 60).ShouldSucceed();

        dish.AddAppearance(movie, null, " A scene. ", "Blu-ray", 60).ShouldFail("appearance.duplicate");
        dish.AddAppearance(movie, null, "A scene.", "Blu-ray", 61).ShouldSucceed();
        dish.AddAppearance(movie, null, "Another.", "Blu-ray", 60).ShouldSucceed();
        dish.AddAppearance(Samples.Movie(), null, "A scene.", "Blu-ray", 60).ShouldSucceed();

        Assert.Equal(4, dish.Appearances.Count);

        var (first, second) = (dish.Appearances.First(), dish.Appearances.ElementAt(1));
        dish.ChangeAppearance(second, movie, null, "A scene. ", "Blu-ray", 60).ShouldFail("appearance.duplicate");
        Assert.Equal(61, second.StartsAtSeconds);
        dish.ChangeAppearance(first, movie, null, "A scene.", "Blu-ray", 60).ShouldSucceed();
    }

    [Fact]
    public void An_unconfirmed_episode_can_stay_empty() =>
        Assert.Null(Samples.Dish().AddAppearance(Samples.Series()).ShouldSucceed().EpisodeId);

    [Fact]
    public void The_episode_belongs_to_the_same_title()
    {
        var dish = Samples.Dish();
        var episode = Samples.Series("other").AddEpisode(1, 1).ShouldSucceed();

        dish.AddAppearance(Samples.Series(), episode).ShouldFail("appearance.episode_id.from_another_title");
        dish.AddAppearance(Samples.Movie(), episode).ShouldFail("appearance.episode_id.from_another_title");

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
    public void Timing_is_verified_only_when_there_is_a_time_and_a_media_version()
    {
        var withoutVersion = Samples.Dish().AddAppearance(Samples.Movie(), mediaVersion: " ", startsAtSeconds: 60)
            .ShouldSucceed();
        withoutVersion.VerifyTiming(Verifier, Now).ShouldFail("appearance.media_version.required");
        Assert.Equal((TimingStatus.Unverified, null), (withoutVersion.TimingStatus, withoutVersion.VerifiedAt));

        var appearance = NewAppearance();

        appearance.VerifyTiming(Verifier, Now).ShouldFail("appearance.starts_at_seconds.required");
        Assert.Equal(TimingStatus.Unverified, appearance.TimingStatus);

        appearance.SetStart(0).ShouldSucceed();
        appearance.VerifyTiming(Verifier, Now).ShouldSucceed();
        Assert.Equal(
            (TimingStatus.Verified, Now, Verifier),
            (appearance.TimingStatus, appearance.VerifiedAt, appearance.VerifiedBy));
    }

    [Fact]
    public void Verification_time_is_kept_in_utc()
    {
        var appearance = NewAppearance();
        appearance.SetStart(60).ShouldSucceed();

        appearance.VerifyTiming(Verifier, Now.ToOffset(TimeSpan.FromHours(-3))).ShouldSucceed();

        Assert.Equal((Now, TimeSpan.Zero), (appearance.VerifiedAt!.Value, appearance.VerifiedAt.Value.Offset));
    }

    [Fact]
    public void Changing_the_time_removes_the_verification()
    {
        var appearance = NewAppearance();
        appearance.SetStart(60).ShouldSucceed();
        appearance.VerifyTiming(Verifier, Now).ShouldSucceed();

        appearance.SetStart(90).ShouldSucceed();

        Assert.Equal(
            (90, TimingStatus.Unverified, null, null),
            (appearance.StartsAtSeconds, appearance.TimingStatus, appearance.VerifiedAt, appearance.VerifiedBy));
    }

    [Fact]
    public void A_rejected_time_keeps_the_verified_one()
    {
        var appearance = NewAppearance();
        appearance.SetStart(60).ShouldSucceed();
        appearance.VerifyTiming(Verifier, Now).ShouldSucceed();

        appearance.SetStart(-1).ShouldFail("appearance.starts_at_seconds.invalid");

        Assert.Equal((60, TimingStatus.Verified), (appearance.StartsAtSeconds, appearance.TimingStatus));
    }

    [Fact]
    public void An_update_replaces_every_field_but_the_slug_of_a_visible_dish()
    {
        var dish = Samples.Dish();

        Update("other", isVisible: true).ShouldFail("dish.slug.locked");
        Assert.Equal("Sample dish", dish.Name);
        Update("sample", isVisible: true).ShouldSucceed();
        Update("other", isVisible: false).ShouldSucceed();

        Assert.Equal(
            ("other", "New", DishCategory.Drink, "glass", "word"),
            (dish.Slug.Value, dish.Name, dish.Category, dish.Illustration.Value, dish.SearchTerms));

        Result<Dish> Update(string slug, bool isVisible) =>
            dish.Update(Samples.Slug(slug), " New ", DishCategory.Drink, Samples.Slug("glass"), " word ", isVisible);
    }

    [Fact]
    public void An_invalid_update_changes_nothing()
    {
        var dish = Samples.Dish();

        Update(" ").ShouldFail("dish.name.required");
        Update("New", (DishCategory)99).ShouldFail("dish.category.invalid");
        Update("New", searchTerms: new string('a', Dish.MaxSearchTermsLength + 1))
            .ShouldFail("dish.search_terms.too_long");

        Assert.Equal(("Sample dish", DishCategory.Food, null), (dish.Name, dish.Category, dish.SearchTerms));

        Result<Dish> Update(string name, DishCategory category = DishCategory.Food, string? searchTerms = null) =>
            dish.Update(dish.Slug, name, category, dish.Illustration, searchTerms, isVisible: false);
    }

    [Fact]
    public void Only_a_change_of_video_or_time_undoes_the_verification()
    {
        var series = Samples.Series();
        var first = series.AddEpisode(1, 1).ShouldSucceed();
        var second = series.AddEpisode(1, 2).ShouldSucceed();
        var other = Samples.Series("other");

        Assert.Equal(TimingStatus.Verified, After(series, first, "New text", "Extended", 60));
        Assert.Equal(TimingStatus.Unverified, After(series, first, "Scene", "Extended", 61));
        Assert.Equal(TimingStatus.Unverified, After(series, first, "Scene", "Extended", null));
        Assert.Equal(TimingStatus.Unverified, After(series, first, "Scene", "Blu-ray", 60));
        Assert.Equal(TimingStatus.Unverified, After(series, second, "Scene", "Extended", 60));
        Assert.Equal(TimingStatus.Unverified, After(series, null, "Scene", "Extended", 60));
        Assert.Equal(TimingStatus.Unverified, After(other, null, "Scene", "Extended", 60));

        TimingStatus After(Title title, Episode? episode, string scene, string mediaVersion, int? start)
        {
            var dish = Samples.Dish();
            var appearance = dish.AddAppearance(series, first, "Scene", "Extended", 60).ShouldSucceed();
            appearance.VerifyTiming(Verifier, Now).ShouldSucceed();
            dish.ChangeAppearance(appearance, title, episode, scene, mediaVersion, start).ShouldSucceed();

            Assert.Equal(
                (title.Id, episode?.Id, scene, mediaVersion, start),
                (appearance.TitleId, appearance.EpisodeId, appearance.Scene, appearance.MediaVersion, appearance.StartsAtSeconds));
            Assert.Equal(appearance.TimingStatus == TimingStatus.Verified, appearance.VerifiedAt is not null);
            Assert.Equal(appearance.TimingStatus == TimingStatus.Verified, appearance.VerifiedBy is not null);
            return appearance.TimingStatus;
        }
    }

    [Fact]
    public void An_invalid_change_keeps_the_scene_as_it_was()
    {
        var dish = Samples.Dish();
        var movie = Samples.Movie();
        var episode = Samples.Series().AddEpisode(1, 1).ShouldSucceed();
        var appearance = dish.AddAppearance(movie, scene: "Scene", mediaVersion: "Blu-ray", startsAtSeconds: 60).ShouldSucceed();
        appearance.VerifyTiming(Verifier, Now).ShouldSucceed();

        dish.AddAppearance(movie, startsAtSeconds: -1).ShouldFail("appearance.starts_at_seconds.invalid");
        dish.ChangeAppearance(appearance, movie, null, "New", null, -1)
            .ShouldFail("appearance.starts_at_seconds.invalid");
        dish.ChangeAppearance(appearance, movie, episode, "New", null, 60)
            .ShouldFail("appearance.episode_id.from_another_title");

        Assert.Equal(("Scene", 60, TimingStatus.Verified), (appearance.Scene, appearance.StartsAtSeconds, appearance.TimingStatus));
        Assert.Single(dish.Appearances);
    }

    private static Appearance NewAppearance() =>
        Samples.Dish().AddAppearance(Samples.Movie(), mediaVersion: "Blu-ray").ShouldSucceed();
}
