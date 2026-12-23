using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Microsoft.Data.Sqlite;

namespace Enigma.Tasks.Core.Storage.Sqlite;

/// <summary>
/// The <see cref="IListRepository"/> over a local SQLite file.
/// </summary>
/// <remarks>
/// SQLite has no asynchronous I/O and its provider's <c>Async</c> methods run synchronously, so the work
/// goes to the thread pool here, once, instead of holding the caller's — usually the UI's — thread.
/// </remarks>
public sealed class SqliteListRepository : IListRepository
{
    private readonly SqliteDatabase _database;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="database">The database to keep the lists in.</param>
    public SqliteListRepository(SqliteDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredList>> GetAllAsync(ListKind kind, CancellationToken cancellationToken = default)
        => Task.Run(() => _database.Use(connection => ReadAll(connection, kind)), cancellationToken);

    /// <inheritdoc />
    public Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(list);

        return Task.Run(
            () => _database.Use(connection =>
            {
                using SqliteTransaction transaction = connection.BeginTransaction();
                Insert(transaction, id, kind, list);
                transaction.Commit();

                return true;
            }),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> UpdateAsync(string id, TaskList list, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(list);

        TaskList snapshot = list.Snapshot();

        return Task.Run(
            () => _database.Use(connection =>
            {
                using SqliteTransaction transaction = connection.BeginTransaction();

                if (Execute(transaction, "UPDATE lists SET name = $name WHERE id = $id;", ("$id", id), ("$name", snapshot.Name)) == 0)
                {
                    return false;
                }

                Execute(transaction, "DELETE FROM categories WHERE list_id = $id;", ("$id", id));
                InsertContent(transaction, id, snapshot);
                transaction.Commit();

                return true;
            }),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return Task.Run(
            () => _database.Use(connection =>
            {
                using SqliteTransaction transaction = connection.BeginTransaction();
                bool deleted = Execute(transaction, "DELETE FROM lists WHERE id = $id;", ("$id", id)) > 0;
                transaction.Commit();

                return deleted;
            }),
            cancellationToken);
    }

    /// <summary>
    /// Adds a list inside a transaction the caller owns.
    /// </summary>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="id">The list's identity.</param>
    /// <param name="kind">Which kind it is.</param>
    /// <param name="list">What is in it.</param>
    internal static void Insert(SqliteTransaction transaction, string id, ListKind kind, TaskList list)
    {
        Execute(
            transaction,
            "INSERT INTO lists (id, kind, name, owner_id, version) VALUES ($id, $kind, $name, $owner, 1);",
            ("$id", id),
            ("$kind", KindName(kind)),
            ("$name", list.Name),
            ("$owner", EnsureLocalUser(transaction)));

        InsertContent(transaction, id, list);
    }

    /// <summary>
    /// Runs one statement inside a transaction.
    /// </summary>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="sql">The statement.</param>
    /// <param name="parameters">Its parameters.</param>
    /// <returns>How many rows it changed.</returns>
    internal static int Execute(SqliteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        foreach ((string name, object value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command.ExecuteNonQuery();
    }

    /// <summary>
    /// Makes sure the local file has its one user, who owns every list in it.
    /// </summary>
    /// <param name="transaction">The open transaction.</param>
    /// <returns>The user's identity.</returns>
    private static string EnsureLocalUser(SqliteTransaction transaction)
    {
        Execute(
            transaction,
            "INSERT INTO users (id, name, name_key) VALUES ($id, 'Me', 'me') ON CONFLICT (name_key) DO NOTHING;",
            ("$id", Guid.CreateVersion7().ToString()));

        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT id FROM users WHERE name_key = 'me';";

        return (string)command.ExecuteScalar()!;
    }

    private static void InsertContent(SqliteTransaction transaction, string listId, TaskList list)
    {
        using SqliteCommand category = transaction.Connection!.CreateCommand();
        category.Transaction = transaction;
        category.CommandText = "INSERT INTO categories (list_id, id, position, name) VALUES ($list, $id, $position, $name);";
        category.Parameters.AddWithValue("$list", listId);
        SqliteParameter categoryId = category.Parameters.Add("$id", SqliteType.Text);
        SqliteParameter categoryPosition = category.Parameters.Add("$position", SqliteType.Integer);
        SqliteParameter categoryName = category.Parameters.Add("$name", SqliteType.Text);

        using SqliteCommand item = transaction.Connection!.CreateCommand();
        item.Transaction = transaction;
        item.CommandText =
            "INSERT INTO items (list_id, id, category_id, position, text, done) VALUES ($list, $id, $category, $position, $text, $done);";
        item.Parameters.AddWithValue("$list", listId);
        SqliteParameter itemId = item.Parameters.Add("$id", SqliteType.Text);
        SqliteParameter itemCategory = item.Parameters.Add("$category", SqliteType.Text);
        SqliteParameter itemPosition = item.Parameters.Add("$position", SqliteType.Integer);
        SqliteParameter itemText = item.Parameters.Add("$text", SqliteType.Text);
        SqliteParameter itemDone = item.Parameters.Add("$done", SqliteType.Integer);

        for (int i = 0; i < list.Categories.Count; i++)
        {
            TaskCategory source = list.Categories[i];
            categoryId.Value = source.Id;
            categoryPosition.Value = i;
            categoryName.Value = source.Name;
            category.ExecuteNonQuery();

            itemCategory.Value = source.Id;

            for (int j = 0; j < source.Items.Count; j++)
            {
                itemId.Value = source.Items[j].Id;
                itemPosition.Value = j;
                itemText.Value = source.Items[j].Text;
                itemDone.Value = source.Items[j].Done ? 1 : 0;
                item.ExecuteNonQuery();
            }
        }
    }

    private static IReadOnlyList<StoredList> ReadAll(SqliteConnection connection, ListKind kind)
    {
        // One transaction around the three reads, so another program's save cannot land between them.
        using SqliteTransaction transaction = connection.BeginTransaction(deferred: true);

        List<StoredList> lists = [];
        Dictionary<string, TaskList> byId = new(StringComparer.Ordinal);
        Dictionary<(string List, string Category), TaskCategory> categories = [];

        using (SqliteCommand command = Select(transaction, "SELECT id, name FROM lists WHERE kind = $kind;", kind))
        using (SqliteDataReader reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                StoredList stored = new(reader.GetString(0), new TaskList(reader.GetString(1)));
                lists.Add(stored);
                byId.Add(stored.Id, stored.List);
            }
        }

        using (SqliteCommand command = Select(
            transaction,
            """
            SELECT c.list_id, c.id, c.name
            FROM categories c JOIN lists l ON l.id = c.list_id
            WHERE l.kind = $kind
            ORDER BY c.list_id, c.position;
            """,
            kind))
        using (SqliteDataReader reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                string list = reader.GetString(0);
                TaskCategory category = new(reader.GetString(1), reader.GetString(2));
                byId[list].Categories.Add(category);
                categories.Add((list, category.Id), category);
            }
        }

        using (SqliteCommand command = Select(
            transaction,
            """
            SELECT i.list_id, i.category_id, i.id, i.text, i.done
            FROM items i JOIN lists l ON l.id = i.list_id
            WHERE l.kind = $kind
            ORDER BY i.list_id, i.category_id, i.position;
            """,
            kind))
        using (SqliteDataReader reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                categories[(reader.GetString(0), reader.GetString(1))].Items.Add(
                    new TaskItem(reader.GetString(2), reader.GetString(3), reader.GetInt64(4) != 0));
            }
        }

        return lists;
    }

    private static SqliteCommand Select(SqliteTransaction transaction, string sql, ListKind kind)
    {
        SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$kind", KindName(kind));

        return command;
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
}
