using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Npgsql;

namespace Cozinema.Api.IntegrationTests.Http;

public sealed class UnavailableDatabaseTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/v1/titles/aurora")]
    [InlineData("/api/v1/dishes/pie")]
    [InlineData("/api/v1/search?q=pie")]
    [InlineData("/api/v1/recipes/0199a000-0000-7000-8000-000000000000")]
    public async Task Database_out_of_reach_returns_503_without_internal_details(string path)
    {
        // Port 1 is reserved and has no listener, so the connection is refused.
        await using var api = new ApiFactory(
            "Host=127.0.0.1;Port=1;Database=hidden-db;Username=hidden-user;Password=hidden-password");

        using var response = await api.CreateClient().GetAsync(path, Cancellation);

        await AssertUnavailableAsync(response);
    }

    [Fact]
    public async Task A_query_over_the_time_limit_returns_503()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var owner = NpgsqlDataSource.Create(database.OwnerConnectionString);
        await using var connection = await owner.OpenConnectionAsync(Cancellation);
        await using var transaction = await connection.BeginTransactionAsync(Cancellation);
        await using var command = new NpgsqlCommand("LOCK TABLE titles IN ACCESS EXCLUSIVE MODE", connection, transaction);
        await command.ExecuteNonQueryAsync(Cancellation);
        await using var api = new ApiFactory(database.ApiConnectionString);

        using var response = await api.CreateClient().GetAsync("/api/v1/titles/aurora", Cancellation)
            .WaitAsync(TimeSpan.FromSeconds(15), Cancellation);

        await AssertUnavailableAsync(response);
    }

    [Fact]
    public async Task A_database_that_accepts_the_connection_but_never_answers_returns_503()
    {
        using var silentServer = new TcpListener(IPAddress.Loopback, 0);
        silentServer.Start();
        var port = ((IPEndPoint)silentServer.LocalEndpoint).Port;
        await using var api = new ApiFactory($"Host=127.0.0.1;Port={port};Username=u;Password=p;Timeout=60");

        using var response = await api.CreateClient().GetAsync("/api/v1/titles/aurora", Cancellation)
            .WaitAsync(TimeSpan.FromSeconds(12), Cancellation);

        await AssertUnavailableAsync(response);
    }

    private static async Task AssertUnavailableAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal(
            ["code", "status", "title", "traceId", "type"],
            problem.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal("service_unavailable", problem.GetProperty("code").GetString());
        Assert.Equal("Service Unavailable", problem.GetProperty("title").GetString());
    }
}
