using Cozinema.Infrastructure.Database;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Cozinema.Api.IntegrationTests.PostgresFixture))]

namespace Cozinema.Api.IntegrationTests;

/// <summary>One PostgreSQL server for all the tests. Each test class creates its own database.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string Image =
        "postgres:18.7-alpine@sha256:8b91ad9fee480dd9c050dd82285299bd6922db2a7cf19afb00fdb936ec561ce5";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    /// <summary>Connection of the superuser.</summary>
    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>Creates an empty database whose owner is not a superuser, as in a managed server.</summary>
    public async Task<TestDatabase> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        // Users belong to the server, so each database needs its own.
        var name = $"test_{Guid.NewGuid():N}";
        await using var server = NpgsqlDataSource.Create(ConnectionString);
        await server.ExecuteAsync($"CREATE ROLE {name}_owner LOGIN CREATEROLE PASSWORD 'owner'", cancellationToken);
        await server.ExecuteAsync($"CREATE DATABASE {name} OWNER {name}_owner", cancellationToken);

        return new TestDatabase(
            ConnectionStringFor($"{name}_owner", "owner"),
            ConnectionStringFor($"{name}_api", "it's a \"secret\""));

        string ConnectionStringFor(string user, string password) =>
            new NpgsqlConnectionStringBuilder(ConnectionString)
            {
                Database = name,
                Username = user,
                Password = password,
            }.ConnectionString;
    }

    /// <summary>Creates a database with the tables and the user of the API, but no data.</summary>
    public async Task<TestDatabase> CreateMigratedDatabaseAsync(CancellationToken cancellationToken)
    {
        var database = await CreateDatabaseAsync(cancellationToken);
        await DatabaseMigrator.RunAsync(
            database.OwnerConnectionString, database.ApiConnectionString, NullLogger.Instance, cancellationToken);
        return database;
    }
}

public sealed record TestDatabase(string OwnerConnectionString, string ApiConnectionString);
