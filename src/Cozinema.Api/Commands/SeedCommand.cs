using Cozinema.Infrastructure;
using Cozinema.Infrastructure.Seeding;

namespace Cozinema.Api.Commands;

/// <summary>Adds the development dishes.</summary>
internal static class SeedCommand
{
    public const string Name = "seed";
    private const string AllowProduction = "--allow-production";

    public static Task<int> RunAsync(WebApplicationBuilder builder, string[] args) =>
        ConsoleCommand.RunAsync(builder, Name, (app, logger) =>
        {
            if (app.Environment.IsProduction() && !args.Contains(AllowProduction))
            {
                throw new InvalidOperationException(
                    $"These dishes are for development. To add them to production, use {AllowProduction}.");
            }

            return DatabaseSeeder.RunAsync(
                app.Configuration.GetRequiredConnectionString("Database"), logger, CancellationToken.None);
        });
}
