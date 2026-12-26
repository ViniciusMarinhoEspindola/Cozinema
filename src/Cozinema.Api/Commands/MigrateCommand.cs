using Cozinema.Infrastructure;
using Cozinema.Infrastructure.Database;

namespace Cozinema.Api.Commands;

/// <summary>Updates the schema and the restricted user of the API.</summary>
internal static class MigrateCommand
{
    public const string Name = "migrate";

    public static Task<int> RunAsync(WebApplicationBuilder builder) =>
        ConsoleCommand.RunAsync(builder, Name, (app, logger) => DatabaseMigrator.RunAsync(
            app.Configuration.GetRequiredConnectionString("Migrations"),
            app.Configuration.GetRequiredConnectionString("Database"),
            logger,
            CancellationToken.None));
}
