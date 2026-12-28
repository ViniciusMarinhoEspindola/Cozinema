using Cozinema.Application.Common;
using Cozinema.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Cozinema.Infrastructure.Database;

/// <summary>What every change of the catalog needs when people work at the same time.</summary>
internal static class Edits
{
    /// <summary>
    /// Makes other edits of the same rows wait until this one is saved, for the rules that look at more than one
    /// row. Without <see cref="TrySaveAsync"/>, everything is undone at the end of the request.
    /// </summary>
    /// <param name="context">Connection of the request.</param>
    /// <param name="query">A SELECT with FOR UPDATE.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public static async Task LockAsync(
        this CozinemaDbContext context, FormattableString query, CancellationToken cancellationToken)
    {
        await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlAsync(query, cancellationToken);
    }

    /// <summary>The item, if it still is the version that the person saw.</summary>
    public static Result<T> Expect<T>(this CozinemaDbContext context, T? entity, uint version)
        where T : class =>
        entity is null ? Errors.NotFound
        : context.VersionOf(entity) != version ? Errors.EditConflict
        : entity;

    /// <summary>Null when it was saved. Otherwise nothing was.</summary>
    public static async Task<DomainError?> TrySaveAsync(
        this CozinemaDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            if (context.Database.CurrentTransaction is { } transaction)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Errors.EditConflict;
        }
        catch (DbUpdateException exception) when (ConflictOf(exception) is { } conflict)
        {
            return conflict;
        }
    }

    private static DomainError? ConflictOf(DbUpdateException exception) =>
        (exception.InnerException as PostgresException)?.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => Errors.AlreadyExists,
            PostgresErrorCodes.RestrictViolation => Errors.InUse,

            // What the item points to was deleted in the meantime.
            PostgresErrorCodes.ForeignKeyViolation => Errors.EditConflict,
            _ => null,
        };
}
