using Cozinema.Domain.Accounts;

namespace Cozinema.Domain.Tests.Accounts;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 21, 0, 0, TimeSpan.FromHours(-3));

    [Fact]
    public void A_new_account_is_a_member()
    {
        var user = User.Create("123", " ana@example.com ", " Ana ", Now).ShouldSucceed();

        Assert.Equal(("123", "ana@example.com", "Ana"), (user.GoogleSubject, user.Email, user.DisplayName));
        Assert.Equal(Role.Member, user.Role);
        Assert.Equal((Now, TimeSpan.Zero), (user.CreatedAt, user.CreatedAt.Offset));
    }

    [Theory]
    [InlineData("", "ana@example.com", "user.google_subject.required")]
    [InlineData("123", " ", "user.email.required")]
    public void Subject_and_email_are_required(string subject, string email, string code) =>
        User.Create(subject, email, "Ana", Now).ShouldFail(code);

    [Fact]
    public void Subject_and_email_have_a_limit()
    {
        User.Create(new string('1', User.MaxGoogleSubjectLength + 1), "ana@example.com", "Ana", Now)
            .ShouldFail("user.google_subject.too_long");
        User.Create("123", new string('a', User.MaxEmailLength + 1), "Ana", Now).ShouldFail("user.email.too_long");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Without_a_name_the_email_is_not_shown(string? name) =>
        Assert.Equal(User.DefaultDisplayName, User.Create("123", "ana@example.com", name, Now).ShouldSucceed().DisplayName);

    [Fact]
    public void A_long_name_is_cut_without_breaking_a_character()
    {
        var plain = new string('a', User.MaxDisplayNameLength);
        var beforeTheLimit = new string('a', User.MaxDisplayNameLength - 1);

        Assert.Equal(plain, User.Create("123", "a@example.com", plain + "b", Now).ShouldSucceed().DisplayName);
        Assert.Equal(
            beforeTheLimit, User.Create("123", "a@example.com", beforeTheLimit + "🍜", Now).ShouldSucceed().DisplayName);
    }

    [Fact]
    public void Profile_follows_google_and_keeps_the_role()
    {
        var user = User.Create("123", "ana@example.com", "Ana", Now).ShouldSucceed();
        user.ChangeRole(Role.Administrator);

        user.UpdateProfile("new@example.com", "Ana Maria").ShouldSucceed();
        user.UpdateProfile(" ", "Other").ShouldFail("user.email.required");

        Assert.Equal(("new@example.com", "Ana Maria"), (user.Email, user.DisplayName));
        Assert.Equal(Role.Administrator, user.Role);
    }
}
