namespace Cozinema.Domain.Catalog;

/// <summary>A scene where the dish appears. Created by <see cref="Dish.AddAppearance"/>.</summary>
public sealed class Appearance
{
    public const int MaxSceneLength = 1000;
    public const int MaxMediaVersionLength = 100;

    internal Appearance(Guid id, Guid dishId, Guid titleId, Guid? episodeId, string? scene, string? mediaVersion)
    {
        Id = id;
        DishId = dishId;
        TitleId = titleId;
        EpisodeId = episodeId;
        Scene = scene;
        MediaVersion = mediaVersion;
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

    /// <summary>Changes the time. A previous verification does not cover the new value.</summary>
    public Result<TimingStatus> SetStart(int? seconds)
    {
        if (seconds < 0)
        {
            return new DomainError("appearance.start.invalid", "The time cannot be negative.");
        }

        StartsAtSeconds = seconds;
        TimingStatus = TimingStatus.Unverified;
        VerifiedAt = null;
        return TimingStatus;
    }

    public Result<TimingStatus> VerifyTiming(DateTimeOffset verifiedAt)
    {
        if (StartsAtSeconds is null)
        {
            return new DomainError("appearance.start.required", "There is no time to verify.");
        }

        TimingStatus = TimingStatus.Verified;

        // The database only stores UTC.
        VerifiedAt = verifiedAt.ToUniversalTime();
        return TimingStatus;
    }
}
