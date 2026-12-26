using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Cozinema.Infrastructure.Database;

/// <summary>User that reads and writes data but cannot change the schema.</summary>
internal sealed class ApiDatabaseUser
{
    public const string StatementTimeout = "5s";

    // format() quotes the names and values, because these commands do not accept parameters.
    private const string CommandsSql = $"""
        SELECT format('CREATE ROLE %I', @user) WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = @user)
        UNION ALL SELECT format('ALTER ROLE %I LOGIN PASSWORD %L', @user, @password)
        UNION ALL SELECT format('ALTER ROLE %I SET statement_timeout = %L', @user, '{StatementTimeout}')
        UNION ALL SELECT format('REVOKE TEMPORARY ON DATABASE %I FROM PUBLIC', current_database())
        UNION ALL SELECT format('REVOKE ALL ON DATABASE %I FROM %I', current_database(), @user)
        UNION ALL SELECT format('GRANT CONNECT ON DATABASE %I TO %I', current_database(), @user)
        UNION ALL SELECT format('REVOKE CREATE ON SCHEMA public FROM PUBLIC, %I', @user)
        UNION ALL SELECT format('GRANT USAGE ON SCHEMA public TO %I', @user)
        UNION ALL SELECT format('REVOKE ALL ON ALL TABLES IN SCHEMA public FROM %I', @user)
        UNION ALL SELECT format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO %I', @user)
        UNION ALL SELECT format('REVOKE ALL ON public.%I FROM %I', '{HistoryRepository.DefaultTableName}', @user)
        """;

    private readonly string _password;

    private ApiDatabaseUser(string name, string password)
    {
        Name = name;
        _password = password;
    }

    public string Name { get; }

    public static ApiDatabaseUser From(string apiConnectionString, string ownerConnectionString)
    {
        var api = new NpgsqlConnectionStringBuilder(apiConnectionString);
        if (string.IsNullOrEmpty(api.Username) || string.IsNullOrEmpty(api.Password))
        {
            throw new InvalidOperationException("Connection string 'Database' needs a user and a password.");
        }

        if (api.Username == new NpgsqlConnectionStringBuilder(ownerConnectionString).Username)
        {
            throw new InvalidOperationException(
                "Connection strings 'Database' and 'Migrations' need different users.");
        }

        return new ApiDatabaseUser(api.Username, api.Password);
    }

    // REVOKE does not reach administrative rights, ownership or what comes from another role.
    public async Task EnsureNotPrivilegedAsync(NpgsqlDataSource owner, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT FROM pg_roles AS role
                WHERE rolname = @user AND (
                    rolsuper OR rolcreaterole OR rolcreatedb OR rolbypassrls
                    OR EXISTS (SELECT FROM pg_auth_members WHERE member = role.oid)
                    OR EXISTS (
                        SELECT FROM pg_shdepend
                        WHERE refclassid = 'pg_authid'::regclass AND refobjid = role.oid AND deptype = 'o')))
            """;
        await using var command = owner.CreateCommand(sql);
        command.Parameters.AddWithValue("user", Name);
        if (await command.ExecuteScalarAsync(cancellationToken) is true)
        {
            throw new InvalidOperationException(
                $"User '{Name}' cannot serve the API: it is an administrator, owns something or belongs to a role.");
        }
    }

    public async Task ApplyAsync(NpgsqlDataSource owner, CancellationToken cancellationToken)
    {
        await using var connection = await owner.OpenConnectionAsync(cancellationToken);

        // All or nothing, so a running API never loses access halfway.
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        foreach (var sql in await GetCommandsAsync(connection, cancellationToken))
        {
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<List<string>> GetCommandsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(CommandsSql, connection);
        command.Parameters.AddWithValue("user", Name);

        // Hashed here, so the password never reaches the server log, not even when a command fails.
        command.Parameters.AddWithValue("password", ScramSha256.Hash(_password));

        var commands = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            commands.Add(reader.GetString(0));
        }

        return commands;
    }
}
