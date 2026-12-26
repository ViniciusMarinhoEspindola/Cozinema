using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Cozinema.Infrastructure.Database;

internal sealed class DatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    // Failures and timeouts surface as exceptions, which the health check service reports as unhealthy.
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        // Npgsql may ignore the token while a server accepts the connection but never answers.
        // WaitAsync stops waiting anyway, and the connection timeout ends the abandoned attempt.
        await PingAsync(cancellationToken).WaitAsync(cancellationToken);

        return HealthCheckResult.Healthy();
    }

    private async Task PingAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(cancellationToken);
    }
}
