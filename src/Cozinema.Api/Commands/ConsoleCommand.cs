namespace Cozinema.Api.Commands;

/// <summary>Work that ends, run with the configuration of the API but without starting it.</summary>
internal static partial class ConsoleCommand
{
    /// <returns>Exit code of the process.</returns>
    public static async Task<int> RunAsync(
        WebApplicationBuilder builder, string name, Func<WebApplication, ILogger, Task> work)
    {
        await using var app = builder.Build();
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger($"Cozinema.{name}");

        try
        {
            await work(app, logger);
            return 0;
        }
        catch (Exception exception)
        {
            LogFailure(logger, exception, name);
            return 1;
        }
    }

    [LoggerMessage(LogLevel.Critical, "Command '{Name}' failed")]
    private static partial void LogFailure(ILogger logger, Exception exception, string name);
}
