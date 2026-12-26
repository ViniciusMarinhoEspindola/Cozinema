using Cozinema.Domain.Catalog;

namespace Cozinema.Domain.Tests.Catalog;

public sealed class SlugTests
{
    [Theory]
    [InlineData("lamen")]
    [InlineData("lamen-com-presunto")]
    [InlineData("86")]
    public void Accepts_lowercase_letters_digits_and_single_hyphens(string value) =>
        Assert.Equal(value, Slug.Create(value).ShouldSucceed().Value);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Lamen")]
    [InlineData("lámen")]
    [InlineData("lamen presunto")]
    [InlineData("-lamen")]
    [InlineData("lamen-")]
    [InlineData("lamen--presunto")]
    [InlineData("lamen/presunto")]
    [InlineData("lamen\n")]
    public void Rejects_other_formats(string value) => Slug.Create(value).ShouldFail("slug.invalid");

    [Fact]
    public void Rejects_text_above_the_limit()
    {
        Slug.Create(new string('a', Slug.MaxLength)).ShouldSucceed();
        Slug.Create(new string('a', Slug.MaxLength + 1)).ShouldFail("slug.invalid");
    }

    [Fact]
    public void Slugs_with_the_same_text_are_equal() =>
        Assert.Equal(Slug.Create("lamen").ShouldSucceed(), Slug.Create("lamen").ShouldSucceed());
}
