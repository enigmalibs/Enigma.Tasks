using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Resources;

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
public sealed class SqlListRepository : IListRepository
{
    /// <summary>
    /// How many rows one <c>INSERT</c> carries at most: over a network each statement is a round trip,
    /// and the engines limit how many parameters one can have.
    /// </summary>
    private const int RowsPerStatement = 200;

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

    /// <inheritdoc />
    public Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(userName);

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                if (!await OwnsAsync(connection, transaction, id, user, token).ConfigureAwait(false))
                {
                    return new ShareResult(ShareOutcome.NotOwner, null);
                }

                object? member = await ScalarAsync(
                    connection,
                    transaction,
                    "SELECT id FROM users WHERE name_key = @key;",
                    token,
                    ("@key", Profiles.Key(userName))).ConfigureAwait(false);

                if (member is not string memberId)
                {
                    return new ShareResult(ShareOutcome.UnknownUser, null);
                }

                if (memberId == user)
                {
                    return new ShareResult(ShareOutcome.Self, null);
                }

                int added = await ExecuteAsync(
                    connection,
                    transaction,
                    "INSERT INTO list_members (list_id, user_id) VALUES (@id, @member) ON CONFLICT (list_id, user_id) DO NOTHING;",
                    token,
                    ("@id", id),
                    ("@member", memberId)).ConfigureAwait(false);

                return new ShareResult(
                    added > 0 ? ShareOutcome.Shared : ShareOutcome.AlreadyShared,
                    await ReadOwnSharingAsync(connection, transaction, id, user, token).ConfigureAwait(false));
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    DELETE FROM list_members
                    WHERE list_id = @id AND EXISTS (SELECT 1 FROM lists WHERE lists.id = @id AND lists.owner_id = @user);
                    """,
                    token,
                    ("@id", id),
                    ("@user", user)).ConfigureAwait(false);

                return await OwnsAsync(connection, transaction, id, user, token).ConfigureAwait(false);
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
    /// Runs one statement inside a transaction the caller owns.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="sql">The statement.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <param name="parameters">Its parameters.</param>
    /// <returns>How many rows it changed.</returns>
    internal static async Task<int> ExecuteAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = Command(connection, transaction, sql, parameters);

        await using (command.ConfigureAwait(false))
        {
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Finds a person by name inside a transaction the caller owns, adding them the first time.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="name">Their name.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>Their identity.</returns>
    /// <exception cref="ListStorageException">The name cannot be used.</exception>
    internal static async Task<string> EnsureUserAsync(
        DbConnection connection,
        DbTransaction transaction,
        string name,
        CancellationToken cancellationToken)
    {
        if (Profiles.Check(name) is { } problem)
        {
            throw new ListStorageException(problem);
        }

        string key = Profiles.Key(name);

        await ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO users (id, name, name_key) VALUES (@id, @name, @key) ON CONFLICT (name_key) DO NOTHING;",
            cancellationToken,
            ("@id", Guid.CreateVersion7().ToString()),
            ("@name", name.Trim()),
            ("@key", key)).ConfigureAwait(false);

        return await ReadUserAsync(
            connection,
            transaction,
            "SELECT id FROM users WHERE name_key = @key;",
            cancellationToken,
            ("@key", key)).ConfigureAwait(false);
    }

    /// <summary>
    /// Adds a list inside a transaction the caller owns.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="id">The list's identity.</param>
    /// <param name="kind">Which kind it is.</param>
    /// <param name="ownerId">The identity of the person it belongs to.</param>
    /// <param name="list">What is in it.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once every row is written.</returns>
    internal static async Task InsertAsync(
        DbConnection connection,
        DbTransaction transaction,
        string id,
        ListKind kind,
        string ownerId,
        TaskList list,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO lists (id, kind, name, owner_id, version) VALUES (@id, @kind, @name, @user, 1);",
            cancellationToken,
            ("@id", id),
            ("@kind", KindName(kind)),
            ("@name", list.Name),
            ("@user", ownerId)).ConfigureAwait(false);

        await InsertContentAsync(connection, transaction, id, list, cancellationToken).ConfigureAwait(false);
    }

    private static async Task InsertContentAsync(
        DbConnection connection,
        DbTransaction transaction,
        string listId,
        TaskList list,
        CancellationToken cancellationToken)
    {
        List<object[]> categories = [];
        List<object[]> items = [];

        for (int i = 0; i < list.Categories.Count; i++)
        {
            TaskCategory category = list.Categories[i];
            categories.Add([category.Id, i, category.Name]);

            for (int j = 0; j < category.Items.Count; j++)
            {
                TaskItem item = category.Items[j];
                items.Add([item.Id, category.Id, j, item.Text, item.Done]);
            }
        }

        await InsertRowsAsync(
            connection,
            transaction,
            "categories",
            ["id", "position", "name"],
            listId,
            categories,
            cancellationToken).ConfigureAwait(false);
        await InsertRowsAsync(
            connection,
            transaction,
            "items",
            ["id", "category_id", "position", "text", "done"],
            listId,
            items,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Adds rows of one list, several to a statement.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="table">The table, whose first column is <c>list_id</c>.</param>
    /// <param name="columns">Its other columns.</param>
    /// <param name="listId">The list's identity.</param>
    /// <param name="rows">The values of the other columns, row by row.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    private static async Task InsertRowsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string table,
        string[] columns,
        string listId,
        List<object[]> rows,
        CancellationToken cancellationToken)
    {
        for (int start = 0; start < rows.Count; start += RowsPerStatement)
        {
            int count = Math.Min(RowsPerStatement, rows.Count - start);
            StringBuilder sql = new($"INSERT INTO {table} (list_id, {string.Join(", ", columns)}) VALUES ");
            List<(string Name, object Value)> parameters = [("@list", listId)];

            for (int row = 0; row < count; row++)
            {
                sql.Append(row == 0 ? "(@list" : ", (@list");

                for (int column = 0; column < columns.Length; column++)
                {
                    string name = string.Create(CultureInfo.InvariantCulture, $"@{columns[column]}{row}");
                    sql.Append(", ").Append(name);
                    parameters.Add((name, rows[start + row][column]));
                }

                sql.Append(')');
            }

            await ExecuteAsync(
                connection,
                transaction,
                sql.Append(';').ToString(),
                cancellationToken,
                [.. parameters]).ConfigureAwait(false);
        }
    }

    private static async Task<IReadOnlyList<StoredList>> ReadAllAsync(
        DbConnection connection,
        DbTransaction transaction,
        string user,
        ListKind kind,
        CancellationToken cancellationToken)
    {
        List<StoredList> lists = [];
        Dictionary<string, TaskList> byId = new(StringComparer.Ordinal);
        Dictionary<string, List<string>> members = new(StringComparer.Ordinal);
        Dictionary<(string List, string Category), TaskCategory> categories = [];

        await ReadAsync(
            $"""
            SELECT l.id, l.name, l.version, l.owner_id, o.name
            FROM lists l JOIN users o ON o.id = l.owner_id
            WHERE l.kind = @kind AND {Visible};
            """,
            row =>
            {
                List<string> sharedWith = [];
                StoredList stored = new(
                    row.GetString(0),
                    new TaskList(row.GetString(1)),
                    row.GetInt32(2),
                    new ListSharing(row.GetString(3) == user, row.GetString(4), sharedWith));
                lists.Add(stored);
                byId.Add(stored.Id, stored.List);
                members.Add(stored.Id, sharedWith);
            }).ConfigureAwait(false);

        await ReadAsync(
            $"""
            SELECT m.list_id, u.name
            FROM list_members m JOIN users u ON u.id = m.user_id JOIN lists l ON l.id = m.list_id
            WHERE l.kind = @kind AND {Visible}
            ORDER BY m.list_id, u.name_key;
            """,
            row =>
            {
                if (members.TryGetValue(row.GetString(0), out List<string>? sharedWith))
                {
                    sharedWith.Add(row.GetString(1));
                }
            }).ConfigureAwait(false);

        await ReadAsync(
            $"""
            SELECT c.list_id, c.id, c.name
            FROM categories c JOIN lists l ON l.id = c.list_id
            WHERE l.kind = @kind AND {Visible}
            ORDER BY c.list_id, c.position;
            """,
            row =>
            {
                if (byId.TryGetValue(row.GetString(0), out TaskList? list))
                {
                    TaskCategory category = new(row.GetString(1), row.GetString(2));
                    list.Categories.Add(category);
                    categories.Add((row.GetString(0), category.Id), category);
                }
            }).ConfigureAwait(false);

        await ReadAsync(
            $"""
            SELECT i.list_id, i.category_id, i.id, i.text, i.done
            FROM items i JOIN lists l ON l.id = i.list_id
            WHERE l.kind = @kind AND {Visible}
            ORDER BY i.list_id, i.category_id, i.position;
            """,
            row =>
            {
                if (categories.TryGetValue((row.GetString(0), row.GetString(1)), out TaskCategory? category))
                {
                    category.Items.Add(new TaskItem(row.GetString(2), row.GetString(3), row.GetBoolean(4)));
                }
            }).ConfigureAwait(false);

        return lists;

        Task ReadAsync(string sql, Action<DbDataReader> onRow)
            => QueryAsync(connection, transaction, sql, onRow, cancellationToken, ("@kind", KindName(kind)), ("@user", user));
    }

    /// <summary>
    /// Reads who has a list of the caller's own.
    /// </summary>
    private static async Task<ListSharing> ReadOwnSharingAsync(
        DbConnection connection,
        DbTransaction transaction,
        string id,
        string user,
        CancellationToken cancellationToken)
    {
        string owner = await ReadUserAsync(
            connection,
            transaction,
            "SELECT name FROM users WHERE id = @user;",
            cancellationToken,
            ("@user", user)).ConfigureAwait(false);

        List<string> members = [];
        await QueryAsync(
            connection,
            transaction,
            "SELECT u.name FROM list_members m JOIN users u ON u.id = m.user_id WHERE m.list_id = @id ORDER BY u.name_key;",
            row => members.Add(row.GetString(0)),
            cancellationToken,
            ("@id", id)).ConfigureAwait(false);

        return new ListSharing(true, owner, members);
    }

    /// <summary>
    /// Reads something about a person who is registered.
    /// </summary>
    /// <exception cref="ListStorageException">They are not, or not any more.</exception>
    private static async Task<string> ReadUserAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
        => await ScalarAsync(connection, transaction, sql, cancellationToken, parameters).ConfigureAwait(false) as string
            ?? throw new ListStorageException(CoreText.UserGone);

    private static Task<bool> OwnsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string id,
        string user,
        CancellationToken cancellationToken)
        => ExistsAsync(
            connection,
            transaction,
            "SELECT COUNT(*) FROM lists WHERE id = @id AND owner_id = @user;",
            cancellationToken,
            ("@id", id),
            ("@user", user));

    /// <summary>
    /// Asks a <c>COUNT(*)</c> whether it counts anything. The engines count in different integer types.
    /// </summary>
    private static async Task<bool> ExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
        => Convert.ToInt64(
            await ScalarAsync(connection, transaction, sql, cancellationToken, parameters).ConfigureAwait(false),
            CultureInfo.InvariantCulture) > 0;

    private static async Task<object?> ScalarAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = Command(connection, transaction, sql, parameters);

        await using (command.ConfigureAwait(false))
        {
            return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task QueryAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        Action<DbDataReader> onRow,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = Command(connection, transaction, sql, parameters);

        await using (command.ConfigureAwait(false))
        {
            DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            await using (reader.ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    onRow(reader);
                }
            }
        }
    }

    private static DbCommand Command(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        foreach ((string name, object value) in parameters)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        return command;
    }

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
