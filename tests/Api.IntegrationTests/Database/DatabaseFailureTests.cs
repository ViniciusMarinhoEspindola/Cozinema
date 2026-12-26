using Cozinema.Infrastructure.Database;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

public sealed class DatabaseFailureTests
{
    public static TheoryData<Exception, bool> Failures => new()
    {
        { new NpgsqlException("no connection"), true },
        { new InvalidOperationException("wrapped", new TimeoutException()), true },
        { Postgres(PostgresErrorCodes.QueryCanceled), true },
        { Postgres(PostgresErrorCodes.TooManyConnections), true },
        { Postgres(PostgresErrorCodes.UndefinedTable), false },
        { new InvalidOperationException("a defect"), false },
    };

    [Theory]
    [MemberData(nameof(Failures), DisableDiscoveryEnumeration = true)]
    public void Only_what_may_work_later_is_unavailable(Exception exception, bool unavailable) =>
        Assert.Equal(unavailable, DatabaseFailure.IsUnavailable(exception));

    private static PostgresException Postgres(string code) => new("message", "ERROR", "ERROR", code);
}
