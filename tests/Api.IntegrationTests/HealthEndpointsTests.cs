using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;

namespace Cozinema.Api.IntegrationTests;

public sealed class HealthEndpointsTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // Port 1 is reserved and has no listener, so the connection is refused.
    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=hidden-db;Username=hidden-user;Password=hidden-password";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ready_returns_200_when_database_responds()
    {
        await using var api = new ApiFactory(postgres.ConnectionString);

        using var response = await api.CreateClient().GetAsync("/health/ready", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ready_returns_503_without_internal_details_when_database_is_down()
    {
        await using var api = new ApiFactory(UnreachableDatabase);

        using var response = await api.CreateClient().GetAsync("/health/ready", Cancellation);

        await AssertUnavailableAsync(response);
    }

    [Fact]
    public async Task Ready_returns_503_when_database_accepts_the_connection_but_never_answers()
    {
        using var silentServer = new TcpListener(IPAddress.Loopback, 0);
        silentServer.Start();
        var port = ((IPEndPoint)silentServer.LocalEndpoint).Port;
        await using var api = new ApiFactory($"Host=127.0.0.1;Port={port};Username=hidden-user;Password=hidden-password;Timeout=60");

        using var response = await api.CreateClient().GetAsync("/health/ready", Cancellation)
            .WaitAsync(TimeSpan.FromSeconds(15), Cancellation);

        await AssertUnavailableAsync(response);
    }

    [Fact]
    public async Task Live_returns_200_when_database_is_down()
    {
        await using var api = new ApiFactory(UnreachableDatabase);

        using var response = await api.CreateClient().GetAsync("/health/live", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details()
    {
        await using var api = new ApiFactory(UnreachableDatabase);

        using var response = await api.CreateClient().GetAsync("/unknown", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Startup_fails_when_connection_string_is_missing()
    {
        await using var api = new ApiFactory("");

        var error = Assert.Throws<InvalidOperationException>(api.CreateClient);

        Assert.Contains("Connection string 'Database'", error.Message, StringComparison.Ordinal);
    }

    private static async Task AssertUnavailableAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal(503, problem.GetProperty("status").GetInt32());
        Assert.False(problem.TryGetProperty("detail", out _));

        var body = problem.GetRawText();
        Assert.DoesNotContain("hidden", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Npgsql", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("database", body, StringComparison.OrdinalIgnoreCase);
    }
}
