using Cozinema.Application.Common;
using Cozinema.Domain;
using Cozinema.Domain.Catalog;
using Cozinema.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class EditsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private DbContextOptions<CozinemaDbContext> _options = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        _options = new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql(database.ApiConnectionString).Options;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_second_of_two_edits_of_the_same_version_saves_nothing()
    {
        var id = await AddTitleAsync("aurora");
        await using var first = new CozinemaDbContext(_options);
        await using var second = new CozinemaDbContext(_options);
        await RenameAsync(first, id, "First");
        await RenameAsync(second, id, "Second");

        Assert.Null(await first.TrySaveAsync(Cancellation));
        Assert.Equal(Errors.EditConflict, await second.TrySaveAsync(Cancellation));

        await using var after = new CozinemaDbContext(_options);
        Assert.Equal("First", (await after.Titles.SingleAsync(title => title.Id == id, Cancellation)).Name);
    }

    [Fact]
    public async Task Only_the_version_that_was_seen_can_be_edited()
    {
        var id = await AddTitleAsync("aurora");
        await using var context = new CozinemaDbContext(_options);
        var title = await context.Titles.SingleAsync(title => title.Id == id, Cancellation);
        var seen = context.VersionOf(title);

        Assert.Same(title, context.Expect(title, seen).Value);
        Assert.Equal(Errors.NotFound, context.Expect<Title>(null, seen).Error);

        context.Entry(title).Property(entity => entity.Name).CurrentValue = "Changed";
        Assert.Null(await context.TrySaveAsync(Cancellation));

        Assert.Equal(Errors.EditConflict, context.Expect(title, seen).Error);
    }

    [Fact]
    public async Task A_repeated_value_already_exists()
    {
        await AddTitleAsync("aurora");
        await using var context = new CozinemaDbContext(_options);
        context.Titles.Add(NewTitle("aurora"));

        Assert.Equal(Errors.AlreadyExists, await context.TrySaveAsync(Cancellation));
    }

    [Fact]
    public async Task What_something_else_needs_is_not_deleted()
    {
        var id = await AddTitleAsync("aurora");
        await using (var other = new CozinemaDbContext(_options))
        {
            var series = await other.Titles.SingleAsync(title => title.Id == id, Cancellation);
            Assert.True(series.AddEpisode(1, 1).IsSuccess);
            Assert.Null(await other.TrySaveAsync(Cancellation));
        }

        await using var context = new CozinemaDbContext(_options);
        context.Titles.Remove(await context.Titles.SingleAsync(title => title.Id == id, Cancellation));

        Assert.Equal(Errors.InUse, await context.TrySaveAsync(Cancellation));
    }

    [Fact]
    public async Task A_locked_row_makes_the_next_edit_wait_and_see_the_result()
    {
        var id = await AddTitleAsync("aurora");
        await using var first = new CozinemaDbContext(_options);
        await using var second = new CozinemaDbContext(_options);
        await first.LockAsync($"SELECT 1 FROM titles WHERE id = {id} FOR UPDATE", Cancellation);
        await RenameAsync(first, id, "First");

        var waiting = second.LockAsync($"SELECT 1 FROM titles WHERE id = {id} FOR UPDATE", Cancellation);
        Assert.NotSame(waiting, await Task.WhenAny(waiting, Task.Delay(300, Cancellation)));

        Assert.Null(await first.TrySaveAsync(Cancellation));
        await waiting;
        Assert.Equal("First", (await second.Titles.SingleAsync(title => title.Id == id, Cancellation)).Name);
    }

    private static async Task RenameAsync(CozinemaDbContext context, Guid id, string name)
    {
        var title = await context.Titles.SingleAsync(title => title.Id == id, Cancellation);
        context.Entry(title).Property(entity => entity.Name).CurrentValue = name;
    }

    private static Title NewTitle(string slug) =>
        Title.Create(Slug.Create(slug).Value!, "Aurora", TitleType.Series, isAnime: false).Value!;

    private async Task<Guid> AddTitleAsync(string slug)
    {
        await using var context = new CozinemaDbContext(_options);
        var title = NewTitle(slug);
        context.Titles.Add(title);
        Assert.Null(await context.TrySaveAsync(Cancellation));
        return title.Id;
    }
}
