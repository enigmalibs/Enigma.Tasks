using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage.Sql;

/// <summary>
/// The <see cref="IListRepository"/> over a SQL database, whichever engine it is.
/// </summary>
/// <remarks>
/// <para>
/// Only what every engine here understands: the statements are portable, the types are those of
/// <c>System.Data.Common</c>, and what tells one engine from another stays in its
/// <see cref="IListDatabase"/>.
/// </para>
/// <para>
/// Every operation is one connection and one transaction, and starts by making sure that the person it is
/// done for exists.
/// </para>
/// </remarks>
public sealed partial class SqlListRepository : IListRepository
{
    /// <summary>
    /// The lists <c>@user</c> sees, <c>l</c> being the list: their own, and those shared with them.
    /// </summary>
    private const string Visible =
        "(l.owner_id = @user OR EXISTS (SELECT 1 FROM list_members own WHERE own.list_id = l.id AND own.user_id = @user))";

    private readonly IListDatabase _database;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="database">The database to keep the lists in.</param>
    public SqlListRepository(IListDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
    }

    /// <inheritdoc />
    /// <remarks>
    /// One snapshot for all the reads, so that somebody else's save cannot land between them.
    /// </remarks>
    public Task<IReadOnlyList<StoredList>> GetAllAsync(ListKind kind, CancellationToken cancellationToken = default)
        => InTransactionAsync(
            IsolationLevel.RepeatableRead,
            (connection, transaction, user, token) => ReadAllAsync(connection, transaction, user, kind, token),
            cancellationToken);

    /// <inheritdoc />
    public Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(list);

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                await InsertAsync(connection, transaction, id, kind, user, list, token).ConfigureAwait(false);

                return true;
            },
            cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Two saves of one version cannot both pass: the second one waits for the row, then finds it at the
    /// next version.
    /// </remarks>
    public Task<UpdateResult> UpdateAsync(string id, TaskList list, int version, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(list);

        TaskList snapshot = list.Snapshot();

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                int updated = await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    UPDATE lists SET name = @name, version = version + 1
                    WHERE id = @id AND version = @version
                      AND (owner_id = @user OR EXISTS (SELECT 1 FROM list_members own WHERE own.list_id = lists.id AND own.user_id = @user));
                    """,
                    token,
                    ("@name", snapshot.Name),
                    ("@id", id),
                    ("@version", version),
                    ("@user", user)).ConfigureAwait(false);

                if (updated == 0)
                {
                    return await ExistsAsync(
                        connection,
                        transaction,
                        $"SELECT COUNT(*) FROM lists l WHERE l.id = @id AND {Visible};",
                        token,
                        ("@id", id),
                        ("@user", user)).ConfigureAwait(false)
                        ? UpdateResult.Changed
                        : UpdateResult.Gone;
                }

                await ExecuteAsync(
                    connection,
                    transaction,
                    "DELETE FROM categories WHERE list_id = @id;",
                    token,
                    ("@id", id)).ConfigureAwait(false);
                await InsertContentAsync(connection, transaction, id, snapshot, token).ConfigureAwait(false);

                return UpdateResult.Saved;
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                int deleted = await ExecuteAsync(
                    connection,
                    transaction,
                    "DELETE FROM lists WHERE id = @id AND owner_id = @user;",
                    token,
                    ("@id", id),
                    ("@user", user)).ConfigureAwait(false);

                if (deleted == 0)
                {
                    // Not their own: what a member removes is their own share in it.
                    deleted = await ExecuteAsync(
                        connection,
                        transaction,
                        "DELETE FROM list_members WHERE list_id = @id AND user_id = @user;",
                        token,
                        ("@id", id),
                        ("@user", user)).ConfigureAwait(false);
                }

                return deleted > 0;
            },
            cancellationToken);
    }

    /// <summary>
    /// What the database calls a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its name in the <c>kind</c> columns.</returns>
    internal static string KindName(ListKind kind) => kind switch
    {
        ListKind.List => "list",
        ListKind.Catalog => "catalog",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>
    /// Runs one operation: a connection, a transaction committed when the work returns and rolled back
    /// when it throws, and the identity of the person it is done for.
    /// </summary>
    /// <typeparam name="T">What it produces.</typeparam>
    /// <param name="isolation">What the transaction must not see change.</param>
    /// <param name="work">The operation.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>What <paramref name="work"/> returned.</returns>
    private Task<T> InTransactionAsync<T>(
        IsolationLevel isolation,
        Func<DbConnection, DbTransaction, string, CancellationToken, Task<T>> work,
        CancellationToken cancellationToken)
        => _database.UseAsync(
            async (connection, token) =>
            {
                DbTransaction transaction = await connection.BeginTransactionAsync(isolation, token).ConfigureAwait(false);

                await using (transaction.ConfigureAwait(false))
                {
                    string user = await EnsureUserAsync(connection, transaction, _database.UserName, token).ConfigureAwait(false);
                    T result = await work(connection, transaction, user, token).ConfigureAwait(false);
                    await transaction.CommitAsync(token).ConfigureAwait(false);

                    return result;
                }
            },
            cancellationToken);
}
