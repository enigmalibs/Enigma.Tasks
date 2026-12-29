using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage.Sql;

// What is in the lists: writing it, and reading it back.
public sealed partial class SqlListRepository
{
    /// <summary>
    /// How many rows one <c>INSERT</c> carries at most: over a network each statement is a round trip,
    /// and the engines limit how many parameters one can have.
    /// </summary>
    private const int RowsPerStatement = 200;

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
    /// <exception cref="UnknownUserException">The database does not know <paramref name="ownerId"/>.</exception>
    internal static async Task InsertAsync(
        DbConnection connection,
        DbTransaction transaction,
        string id,
        ListKind kind,
        string ownerId,
        TaskList list,
        CancellationToken cancellationToken)
    {
        // From the owner's row, so that nothing is added for somebody who has none.
        int added = await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO lists (id, kind, name, owner_id, version)
            SELECT @id, @kind, @name, u.id, 1 FROM users u WHERE u.id = @user;
            """,
            cancellationToken,
            ("@id", id),
            ("@kind", KindName(kind)),
            ("@name", list.Name),
            ("@user", ownerId)).ConfigureAwait(false);

        if (added == 0)
        {
            throw new UnknownUserException();
        }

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

    /// <summary>
    /// Reads every list or catalog a person sees.
    /// </summary>
    /// <exception cref="UnknownUserException">The database does not know them.</exception>
    private static async Task<IReadOnlyList<StoredList>> ReadAllAsync(
        DbConnection connection,
        DbTransaction transaction,
        string user,
        ListKind kind,
        CancellationToken cancellationToken)
    {
        bool known = false;
        List<StoredList> lists = [];
        Dictionary<string, TaskList> byId = new(StringComparer.Ordinal);
        Dictionary<string, List<string>> members = new(StringComparer.Ordinal);
        Dictionary<(string List, string Category), TaskCategory> categories = [];

        // From the person's row, which comes alone when they have no list: somebody the database does not know
        // must not be taken for somebody who has none.
        await ReadAsync(
            $"""
            SELECT l.id, l.name, l.version, l.owner_id, o.name
            FROM users me
            LEFT JOIN lists l ON l.kind = @kind AND {Visible}
            LEFT JOIN users o ON o.id = l.owner_id
            WHERE me.id = @user;
            """,
            row =>
            {
                known = true;

                if (row.IsDBNull(0))
                {
                    return;
                }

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

        if (!known)
        {
            throw new UnknownUserException();
        }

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
}
