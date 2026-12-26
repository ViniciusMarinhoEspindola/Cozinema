using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Cozinema.Infrastructure.Database;

/// <summary>Updates the schema and the restricted user of the API. Safe to run again.</summary>
public static partial class DatabaseMigrator
{
    // Creating an index can take long.
    private static readonly TimeSpan MigrationTimeout = TimeSpan.FromMinutes(10);

    /// <param name="ownerConnectionString">User that owns the schema and can create users.</param>
    /// <param name="apiConnectionString">Its user and password are given to the restricted user.</param>
    /// <param name="logger">Receives the progress.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public static async Task RunAsync(
        string ownerConnectionString,
        string apiConnectionString,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var apiUser = ApiDatabaseUser.From(apiConnectionString, ownerConnectionString);
        await using var dataSource = NpgsqlDataSource.Create(ownerConnectionString);
        await apiUser.EnsureNotPrivilegedAsync(dataSource, cancellationToken);

        var options = new DbContextOptionsBuilder<CozinemaDbContext>()
            .UseNpgsql(dataSource, npgsql => npgsql.CommandTimeout((int)MigrationTimeout.TotalSeconds))
            .Options;
        await using (var context = new CozinemaDbContext(options))
        {
            var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken);
            LogPending(logger, string.Join(", ", pending));
            await context.Database.MigrateAsync(cancellationToken);
        }

        await apiUser.ApplyAsync(dataSource, cancellationToken);
        LogDone(logger, apiUser.Name);
    }

    [LoggerMessage(LogLevel.Information, "Pending migrations: [{Migrations}]")]
    private static partial void LogPending(ILogger logger, string migrations);

    [LoggerMessage(LogLevel.Information, "Schema is up to date and user '{User}' has access to the data")]
    private static partial void LogDone(ILogger logger, string user);
}
