namespace Cozinema.Domain.Catalog;

/// <summary>A scene where the dish appears. Created by <see cref="Dish.AddAppearance"/>.</summary>
public sealed class Appearance
{
    public const int MaxSceneLength = 1000;
    public const int MaxMediaVersionLength = 100;

    internal Appearance(
        Guid id,
        Guid dishId,
        Guid titleId,
        Guid? episodeId,
        string? scene,
        string? mediaVersion,
        int? startsAtSeconds)
    {
        Id = id;
        DishId = dishId;
        TitleId = titleId;
        EpisodeId = episodeId;
        Scene = scene;
        MediaVersion = mediaVersion;
        StartsAtSeconds = startsAtSeconds;
    }

    public Guid Id { get; private set; }

    public Guid DishId { get; private set; }

    public Guid TitleId { get; private set; }

    public Guid? EpisodeId { get; private set; }

    public string? Scene { get; private set; }

    public string? MediaVersion { get; private set; }

    /// <summary>Only public when <see cref="TimingStatus"/> is <see cref="TimingStatus.Verified"/>.</summary>
    public int? StartsAtSeconds { get; private set; }

    public TimingStatus TimingStatus { get; private set; } = TimingStatus.Unverified;

    public DateTimeOffset? VerifiedAt { get; private set; }

    /// <summary>Account of who verified the time. Never public, and null when the account was deleted.</summary>
    public Guid? VerifiedBy { get; private set; }

    /// <summary>Changes the time. A previous verification does not cover the new value.</summary>
    public Result<TimingStatus> SetStart(int? seconds)
    {
        if (CheckStart(seconds) is { } error)
        {
            return error;
        }

        StartsAtSeconds = seconds;
        UndoVerification();
        return TimingStatus;
    }

    public Result<TimingStatus> VerifyTiming(Guid verifiedBy, DateTimeOffset verifiedAt)
    {
        if (StartsAtSeconds is null)
        {
            return new DomainError("appearance.starts_at_seconds.required", "There is no time to verify.");
        }

        if (MediaVersion is null)
        {
            return new DomainError(
                "appearance.media_version.required", "The time is only true for one version of the video.");
        }

        TimingStatus = TimingStatus.Verified;
        VerifiedBy = verifiedBy;

        // The database only stores UTC.
        VerifiedAt = verifiedAt.ToUniversalTime();
        return TimingStatus;
    }

    /// <summary>
    /// Replaces every field. The verification is about a time in a version of a video, so a new description does
    /// not affect it, and any other change undoes it.
    /// </summary>
    public Result<Appearance> Change(
        Title title, Episode? episode, string? scene, string? mediaVersion, int? startsAtSeconds)
    {
        if (Check(title, episode, scene, mediaVersion, startsAtSeconds) is { } error)
        {
            return error;
        }

        var version = Text.Clean(mediaVersion);
        if ((title.Id, episode?.Id, version, startsAtSeconds) != (TitleId, EpisodeId, MediaVersion, StartsAtSeconds))
        {
            UndoVerification();
        }

        TitleId = title.Id;
        EpisodeId = episode?.Id;
        Scene = Text.Clean(scene);
        MediaVersion = version;
        StartsAtSeconds = startsAtSeconds;
        return this;
    }

    internal bool HasSameContent(Appearance other) =>
        (TitleId, EpisodeId, Scene, MediaVersion, StartsAtSeconds)
        == (other.TitleId, other.EpisodeId, other.Scene, other.MediaVersion, other.StartsAtSeconds);

    internal static DomainError? Check(
        Title title, Episode? episode, string? scene, string? mediaVersion, int? startsAtSeconds) =>
        episode is not null && episode.TitleId != title.Id
            ? new DomainError("appearance.episode_id.from_another_title", "The episode belongs to another title.")
            : Text.CheckOptional(scene, MaxSceneLength, "appearance.scene")
                ?? Text.CheckOptional(mediaVersion, MaxMediaVersionLength, "appearance.media_version")
                ?? CheckStart(startsAtSeconds);

    private static DomainError? CheckStart(int? seconds) =>
        seconds < 0
            ? new DomainError("appearance.starts_at_seconds.invalid", "The time cannot be negative.")
            : null;

    private void UndoVerification()
    {
        TimingStatus = TimingStatus.Unverified;
        VerifiedAt = null;
        VerifiedBy = null;
    }
}
