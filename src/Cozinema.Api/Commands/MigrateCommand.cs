using Cozinema.Infrastructure;
using Cozinema.Infrastructure.Database;

namespace Cozinema.Api.Commands;

/// <summary>Runs with "migrate" as the first argument, instead of starting the API.</summary>
internal static partial class MigrateCommand
{
    public const string Name = "migrate";

    /// <returns>Exit code of the process.</returns>
    public static async Task<int> RunAsync(WebApplicationBuilder builder)
    {
        await using var app = builder.Build();
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(MigrateCommand).FullName!);

        try
        {
            await DatabaseMigrator.RunAsync(
                app.Configuration.GetRequiredConnectionString("Migrations"),
                app.Configuration.GetRequiredConnectionString("Database"),
                logger,
                CancellationToken.None);
            return 0;
        }
        catch (Exception exception)
        {
            LogFailure(logger, exception);
            return 1;
        }
    }

    [LoggerMessage(LogLevel.Critical, "Migration failed")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
