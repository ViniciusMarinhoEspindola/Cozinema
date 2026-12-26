using Cozinema.Application.Search;

namespace Cozinema.Application.Tests.Search;

public sealed class SearchTextTests
{
    [Theory]
    [InlineData("friends t5 e9", "friends", 5, 9)]
    [InlineData("friends t5e9", "friends", 5, 9)]
    [InlineData("friends S5E9", "friends", 5, 9)]
    [InlineData("5x09 friends", "friends", 5, 9)]
    [InlineData("friends temporada 5 episódio 9", "friends", 5, 9)]
    [InlineData("friends, temporada 5, episódio 9", "friends", 5, 9)]
    [InlineData("Friends - S05E09", "friends", 5, 9)]
    [InlineData("friends (t5 e9)", "friends", 5, 9)]
    [InlineData("friends episo\u0301dio 9", "friends", null, 9)]
    [InlineData("friends episódio 9 t5", "friends", 5, 9)]
    [InlineData("friends t5", "friends", 5, null)]
    [InlineData("friends e9", "friends", null, 9)]
    [InlineData("t5 e9", "", 5, 9)]
    [InlineData("anime t5", "", 5, null)]
    public void Season_and_episode_are_recognized(string text, string words, int? season, int? episode) =>
        AssertParsed(text, words, season, episode);

    [Theory]
    [InlineData("24")]
    [InlineData("t5x")]
    [InlineData("xt5")]
    [InlineData("5x")]
    [InlineData("t99999")]
    [InlineData("e")]
    public void What_only_looks_like_an_episode_is_text(string text) => AssertParsed(text, text, null, null);

    [Fact]
    public void A_second_season_stays_as_text() => AssertParsed("friends t5 t6", "friends t6", 5, null);

    [Theory]
    [InlineData("receita de lámen do filme", "lamen")]
    [InlineData("O pão da série", "pao")]
    [InlineData("a viagem de chihiro", "viagem chihiro")]
    [InlineData("série de anime", "serie de anime")]
    [InlineData("temporada", "temporada")]
    public void Empty_words_leave_unless_nothing_else_is_there(string text, string words) =>
        AssertParsed(text, words, null, null);

    [Theory]
    [InlineData("  LÁMEN \t\n Ōrora ", "lamen ōrora")]
    [InlineData("la\u0301men", "lamen")]
    [InlineData("bacon bacon", "bacon")]
    [InlineData("a\0b", "b")]
    [InlineData("100% _ \\ '", "100% _ \\ '")]
    [InlineData(",", ",")]
    [InlineData("- ?", "- ?")]
    [InlineData("“Porco assado” food wars!", "porco assado food wars")]
    [InlineData("white-russian", "white-russian")]
    [InlineData("崖の上のポニョ 기생충", "崖の上のポニョ 기생충")]
    [InlineData("\uFFFE", "\uFFFE")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData(" \0 ", "")]
    public void Text_is_split_into_plain_words(string? text, string words) => AssertParsed(text, words, null, null);

    private static void AssertParsed(string? text, string words, int? season, int? episode)
    {
        var parsed = SearchText.Parse(text);

        Assert.Equal(words, string.Join(' ', parsed.Words));
        Assert.Equal((season, episode), (parsed.Season, parsed.Episode));
    }
}
