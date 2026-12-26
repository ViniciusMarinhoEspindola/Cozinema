using Npgsql;

namespace Cozinema.Infrastructure.Database;

public static class DatabaseFailure
{
    /// <summary>True when trying again later may work: the database is out of reach or took too long.</summary>
    public static bool IsUnavailable(Exception exception)
    {
        // EF Core wraps some of these errors.
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException error)
            {
                return error.IsTransient || error.SqlState == PostgresErrorCodes.QueryCanceled;
            }

            if (current is NpgsqlException or TimeoutException)
            {
                return true;
            }
        }

        return false;
    }
}
