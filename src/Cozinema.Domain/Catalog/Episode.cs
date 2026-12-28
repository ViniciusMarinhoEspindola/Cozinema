namespace Cozinema.Domain.Catalog;

/// <summary>Created by <see cref="Title.AddEpisode"/>.</summary>
public sealed class Episode
{
    internal Episode(Guid id, Guid titleId, int season, int number)
    {
        Id = id;
        TitleId = titleId;
        Season = season;
        Number = number;
    }

    public Guid Id { get; private set; }

    public Guid TitleId { get; private set; }

    public int Season { get; private set; }

    public int Number { get; private set; }

    internal void Change(int season, int number)
    {
        Season = season;
        Number = number;
    }
}
