using Npgsql;

namespace Cozinema.Api.IntegrationTests.Database;

/// <summary>Writes straight to the database, because its constraints cannot depend on the Domain.</summary>
public sealed class AccountSchemaTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Database_rejects_invalid_users()
    {
        var database = await postgres.CreateMigratedDatabaseAsync(Cancellation);
        await using var api = NpgsqlDataSource.Create(database.ApiConnectionString);
        await api.ExecuteAsync(
            """
            INSERT INTO users (id, google_subject, email, display_name, role, created_at)
            SELECT gen_random_uuid(), subject, 'a@example.com', 'A', 'Member', now() FROM unnest(ARRAY['1', '2']) AS subject
            """,
            Cancellation);
        (string Sql, string Constraint)[] cases =
        [
            ("UPDATE users SET google_subject = 'same'", "ix_users_google_subject"),
            ("UPDATE users SET google_subject = ' '", "ck_users_google_subject"),
            ("UPDATE users SET email = ''", "ck_users_email"),
            ("UPDATE users SET display_name = ' '", "ck_users_display_name"),
            ("UPDATE users SET role = 'Owner'", "ck_users_role"),
        ];

        foreach (var (sql, constraint) in cases)
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => api.ExecuteAsync(sql, Cancellation));
            Assert.Equal(constraint, error.ConstraintName);
        }
    }
}
