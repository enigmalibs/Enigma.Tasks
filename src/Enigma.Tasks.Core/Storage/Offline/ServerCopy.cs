using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// The copy of the remote database's lists that is kept on this device, in a file of its own.
/// </summary>
/// <remarks>
/// <para>
/// Each list is there twice: as it is here, and as the server last had it. What differs has yet to be sent, and
/// what the server had is what a merge starts from.
/// </para>
/// <para>
/// The versions the application works with are those of the copy. They move when what is in a list here changes, not
/// when it is sent: a list on screen stays the current one.
/// </para>
/// <para>
/// Lists belong to a scope: a person in a database. Whatever is asked, only one scope answers, so nothing that was
/// changed for one database can be sent to another. Every change is one transaction, which the engine starts by locking
/// the file: two windows of the application can share it.
/// </para>
/// </remarks>
public sealed class ServerCopy
{
    /// <summary>
    /// The version of <see cref="Schema"/>.
    /// </summary>
    private const int SchemaVersion = 1;

    /// <summary>
    /// What an empty file is given.
    /// </summary>
    private const string Schema =
        """
        -- The lists and the catalogs of the remote database. The contents are JSON, always read and written whole.
        CREATE TABLE lists (
            scope          TEXT    NOT NULL,
            id             TEXT    NOT NULL,
            kind           TEXT    NOT NULL,
            version        INTEGER NOT NULL,
            content        TEXT    NOT NULL,
            sharing        TEXT    NOT NULL,

            -- What the server had; nothing when it is not known to have the list.
            server_version INTEGER NOT NULL DEFAULT 0,
            server_content TEXT,

            deleted        INTEGER NOT NULL DEFAULT 0,
            PRIMARY KEY (scope, id)
        );

        -- What the last versions of a list held, for whoever still works from one of them.
        CREATE TABLE history (
            scope   TEXT    NOT NULL,
            id      TEXT    NOT NULL,
            version INTEGER NOT NULL,
            content TEXT    NOT NULL,
            PRIMARY KEY (scope, id, version),
            FOREIGN KEY (scope, id) REFERENCES lists (scope, id) ON DELETE CASCADE
        );

        -- The kinds that were read whole: of any other, what is here is not all there is.
        CREATE TABLE complete (
            scope TEXT NOT NULL,
            kind  TEXT NOT NULL,
            PRIMARY KEY (scope, kind)
        );
        """;

    /// <summary>
    /// What has yet to be sent.
    /// </summary>
    private const string Pending = "(deleted = 1 OR server_content IS NULL OR content <> server_content)";

    private const string Columns = "id, kind, version, content, sharing, server_version, server_content, deleted";

    /// <summary>
    /// How many versions of a list are remembered. Whoever changes a list is seldom more than one behind.
    /// </summary>
    private const int Remembered = 20;

    private readonly SqliteDatabase _database;

    /// <summary>
    /// Initialises a new instance. Nothing is opened or created yet.
    /// </summary>
    /// <param name="path">The file.</param>
    public ServerCopy(string path) => _database = new SqliteDatabase(path, Profiles.Local, Schema, SchemaVersion);

    /// <summary>
    /// Says whose lists a connection gives access to.
    /// </summary>
    /// <param name="connection">The saved connection.</param>
    /// <returns>The scope, or <see langword="null"/> when there is no connection that could be used.</returns>
    internal static string? ScopeOf(RemoteDatabaseSettings? connection)
        => connection is not null
            && PostgresConnectionString.Check(connection) is null
            && Profiles.Check(connection.ProfileName) is null
            ? PostgresConnectionString.Describe(connection) + "\n" + Profiles.Key(connection.ProfileName)
            : null;

    /// <summary>
    /// Reads the lists of one kind.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="kind">Which kind.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The lists, or <see langword="null"/> when the server never gave them: some would be missing.</returns>
    internal Task<IReadOnlyList<StoredList>?> ReadAsync(
        string scope,
        ListKind kind,
        CancellationToken cancellationToken = default)
        => InTransactionAsync<IReadOnlyList<StoredList>?>(
            async (transaction, token) =>
            {
                if (!await IsCompleteAsync(transaction, scope, kind, token).ConfigureAwait(false))
                {
                    return null;
                }

                List<Row> rows = await RowsAsync(transaction, scope, kind, "deleted = 0", token).ConfigureAwait(false);

                return [.. rows.Select(row => new StoredList(
                    row.Id,
                    KeptList.Read(row.Content),
                    row.Version,
                    KeptSharing.Read(row.Sharing)))];
            },
            cancellationToken);

    /// <summary>
    /// Says whether the server gave every list of a kind once.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="kind">Which kind.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns><see langword="true"/> when the copy can stand for the server.</returns>
    internal Task<bool> IsCompleteAsync(string scope, ListKind kind, CancellationToken cancellationToken = default)
        => InTransactionAsync(
            (transaction, token) => IsCompleteAsync(transaction, scope, kind, token),
            cancellationToken);

    /// <summary>
    /// Finds one list, deleted or not.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The list, or <see langword="null"/> when it is not there.</returns>
    internal Task<CopiedList?> FindAsync(string scope, string id, CancellationToken cancellationToken = default)
        => InTransactionAsync(
            async (transaction, token) =>
                (await RowAsync(transaction, scope, id, token).ConfigureAwait(false))?.ToList(),
            cancellationToken);

    /// <summary>
    /// Reads what the server has yet to be told.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="kind">Which kind.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The lists that changed here, the first ones made first.</returns>
    internal Task<IReadOnlyList<CopiedList>> ReadPendingAsync(
        string scope,
        ListKind kind,
        CancellationToken cancellationToken = default)
        => InTransactionAsync<IReadOnlyList<CopiedList>>(
            async (transaction, token) =>
            {
                List<Row> rows = await RowsAsync(transaction, scope, kind, Pending, token).ConfigureAwait(false);

                return [.. rows.Select(row => row.ToList())];
            },
            cancellationToken);

    /// <summary>
    /// Adds a list made here, at version 1.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Its identity.</param>
    /// <param name="kind">Which kind it is.</param>
    /// <param name="list">What is in it.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the list is stored.</returns>
    internal Task AddAsync(
        string scope,
        string id,
        ListKind kind,
        TaskList list,
        CancellationToken cancellationToken = default)
    {
        Row row = new()
        {
            Id = id,
            Kind = kind,
            Version = 1,
            Content = KeptList.Write(list),
            Sharing = KeptSharing.Write(ListSharing.Private),
        };

        return InTransactionAsync(
            (transaction, token) => WriteAsync(transaction, scope, row, token),
            cancellationToken);
    }

    /// <summary>
    /// Replaces what a list holds.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Which list.</param>
    /// <param name="list">What is in it now.</param>
    /// <param name="version">The version the change was made to.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>
    /// Whether it was saved. <see cref="UpdateResult.Merged"/> when something else had changed since: both changes are
    /// there, so the list is not the one given.
    /// </returns>
    internal Task<UpdateResult> SaveAsync(
        string scope,
        string id,
        TaskList list,
        int version,
        CancellationToken cancellationToken = default)
    {
        string content = KeptList.Write(list);

        return InTransactionAsync(
            async (transaction, token) =>
            {
                if (await RowAsync(transaction, scope, id, token).ConfigureAwait(false) is not { IsDeleted: false } row)
                {
                    return UpdateResult.Gone;
                }

                if (version == row.Version)
                {
                    await ReplaceAsync(
                        transaction,
                        scope,
                        row,
                        row with { Version = version + 1, Content = content },
                        token).ConfigureAwait(false);

                    return UpdateResult.Saved;
                }

                if (await RecallAsync(transaction, scope, id, version, token).ConfigureAwait(false) is not { } origin)
                {
                    return UpdateResult.Changed;
                }

                Row merged = row.With(Merge(origin, content, row.Content));
                await ReplaceAsync(transaction, scope, row, merged, token).ConfigureAwait(false);

                return UpdateResult.Merged;
            },
            cancellationToken);
    }

    /// <summary>
    /// Deletes a list here. It is kept, out of sight, until the server was told.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when there was something to delete.</returns>
    internal Task<bool> DeleteAsync(string scope, string id, CancellationToken cancellationToken = default)
        => InTransactionAsync(
            async (transaction, token) => await ExecuteAsync(
                transaction,
                "UPDATE lists SET deleted = 1 WHERE scope = @scope AND id = @id AND deleted = 0;",
                token,
                ("@scope", scope),
                ("@id", id)).ConfigureAwait(false) > 0,
            cancellationToken);

    /// <summary>
    /// Notes that the server took a list.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Which list.</param>
    /// <param name="basis">What was here when it was decided what to send.</param>
    /// <param name="sent">What the server has now: <paramref name="basis"/>, or a merge of it.</param>
    /// <param name="serverVersion">The version the server has it at.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>
    /// <see langword="true"/> when the list is not what it was here any more, because the server had something else.
    /// </returns>
    /// <remarks>
    /// Whatever changed here since <paramref name="basis"/> is kept, and has yet to be sent.
    /// </remarks>
    internal Task<bool> SettleAsync(
        string scope,
        string id,
        TaskList basis,
        TaskList sent,
        int serverVersion,
        CancellationToken cancellationToken = default)
        => InTransactionAsync(
            async (transaction, token) =>
            {
                if (await RowAsync(transaction, scope, id, token).ConfigureAwait(false) is not { } row)
                {
                    return false;
                }

                string accepted = KeptList.Write(sent);
                string merged = Merge(KeptList.Write(basis), row.Content, accepted);
                Row settled = row.With(merged) with { ServerVersion = serverVersion, ServerContent = accepted };
                await ReplaceAsync(transaction, scope, row, settled, token).ConfigureAwait(false);

                return settled.Version != row.Version;
            },
            cancellationToken);

    /// <summary>
    /// Takes what the server has of one kind, whole. What has yet to be sent is left alone.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="kind">Which kind.</param>
    /// <param name="lists">Every list of that kind the server has.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the copy is up to date.</returns>
    internal Task ReceiveAsync(
        string scope,
        ListKind kind,
        IReadOnlyList<StoredList> lists,
        CancellationToken cancellationToken = default)
        => InTransactionAsync(
            async (transaction, token) =>
            {
                Dictionary<string, Row> known = (await RowsAsync(transaction, scope, kind, "1 = 1", token)
                    .ConfigureAwait(false)).ToDictionary(row => row.Id, StringComparer.Ordinal);

                foreach (StoredList list in lists)
                {
                    known.Remove(list.Id, out Row? row);

                    if (row is { IsPending: true })
                    {
                        continue;
                    }

                    string content = KeptList.Write(list.List);
                    Row received = (row?.With(content) ?? new Row
                    {
                        Id = list.Id,
                        Kind = kind,
                        Version = list.Version,
                        Content = content,
                    }) with
                    {
                        Sharing = KeptSharing.Write(list.Sharing),
                        ServerVersion = list.Version,
                        ServerContent = content,
                    };

                    if (received != row)
                    {
                        await ReplaceAsync(transaction, scope, row, received, token).ConfigureAwait(false);
                    }
                }

                foreach (Row gone in known.Values.Where(row => !row.IsPending))
                {
                    await RemoveAsync(transaction, scope, gone.Id, token).ConfigureAwait(false);
                }

                await ExecuteAsync(
                    transaction,
                    "INSERT OR IGNORE INTO complete (scope, kind) VALUES (@scope, @kind);",
                    token,
                    ("@scope", scope),
                    ("@kind", SqlListRepository.KindName(kind))).ConfigureAwait(false);

                return true;
            },
            cancellationToken);

    /// <summary>
    /// Notes who has a list, as the server just said.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Which list.</param>
    /// <param name="sharing">Who has it.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once it is noted.</returns>
    internal Task SetSharingAsync(
        string scope,
        string id,
        ListSharing sharing,
        CancellationToken cancellationToken = default)
        => InTransactionAsync(
            (transaction, token) => ExecuteAsync(
                transaction,
                "UPDATE lists SET sharing = @sharing WHERE scope = @scope AND id = @id;",
                token,
                ("@sharing", KeptSharing.Write(sharing)),
                ("@scope", scope),
                ("@id", id)),
            cancellationToken);

    /// <summary>
    /// Drops a list the server does not have any more, whatever was changed in it here.
    /// </summary>
    /// <param name="scope">Whose.</param>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the list is gone.</returns>
    internal Task RemoveAsync(string scope, string id, CancellationToken cancellationToken = default)
        => InTransactionAsync((transaction, token) => RemoveAsync(transaction, scope, id, token), cancellationToken);

    /// <summary>
    /// Drops the copies of other people's lists and of other databases, but for what was never sent: it exists nowhere
    /// else.
    /// </summary>
    /// <param name="scope">Whose lists stay, or <see langword="null"/> when nobody's do.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once they are gone.</returns>
    internal Task ForgetOthersAsync(string? scope, CancellationToken cancellationToken = default)
        => InTransactionAsync(
            async (transaction, token) =>
            {
                await ExecuteAsync(
                    transaction,
                    $"DELETE FROM lists WHERE scope <> @scope AND NOT {Pending};",
                    token,
                    ("@scope", scope ?? "")).ConfigureAwait(false);
                await ExecuteAsync(
                    transaction,
                    "DELETE FROM complete WHERE scope <> @scope;",
                    token,
                    ("@scope", scope ?? "")).ConfigureAwait(false);

                return true;
            },
            cancellationToken);

    /// <summary>
    /// Merges two contents that were made from a third one, without reading any of them when one side did nothing.
    /// </summary>
    private static string Merge(string origin, string mine, string theirs)
        => origin == mine ? theirs
            : origin == theirs || mine == theirs ? mine
            : KeptList.Write(ListMerge.Merge(KeptList.Read(origin), KeptList.Read(mine), KeptList.Read(theirs)));

    private static async Task<bool> IsCompleteAsync(
        DbTransaction transaction,
        string scope,
        ListKind kind,
        CancellationToken cancellationToken)
    {
        bool found = false;

        await SqlListRepository.QueryAsync(
            transaction.Connection!,
            transaction,
            "SELECT 1 FROM complete WHERE scope = @scope AND kind = @kind;",
            _ => found = true,
            cancellationToken,
            ("@scope", scope),
            ("@kind", SqlListRepository.KindName(kind))).ConfigureAwait(false);

        return found;
    }

    private static async Task<Row?> RowAsync(
        DbTransaction transaction,
        string scope,
        string id,
        CancellationToken cancellationToken)
    {
        Row? row = null;

        await SqlListRepository.QueryAsync(
            transaction.Connection!,
            transaction,
            $"SELECT {Columns} FROM lists WHERE scope = @scope AND id = @id;",
            reader => row = Read(reader),
            cancellationToken,
            ("@scope", scope),
            ("@id", id)).ConfigureAwait(false);

        return row;
    }

    private static async Task<List<Row>> RowsAsync(
        DbTransaction transaction,
        string scope,
        ListKind kind,
        string condition,
        CancellationToken cancellationToken)
    {
        List<Row> rows = [];

        await SqlListRepository.QueryAsync(
            transaction.Connection!,
            transaction,
            $"SELECT {Columns} FROM lists WHERE scope = @scope AND kind = @kind AND {condition} ORDER BY id;",
            reader => rows.Add(Read(reader)),
            cancellationToken,
            ("@scope", scope),
            ("@kind", SqlListRepository.KindName(kind))).ConfigureAwait(false);

        return rows;
    }

    private static Row Read(DbDataReader reader) => new()
    {
        Id = reader.GetString(0),
        Kind = reader.GetString(1) == SqlListRepository.KindName(ListKind.Catalog) ? ListKind.Catalog : ListKind.List,
        Version = reader.GetInt32(2),
        Content = reader.GetString(3),
        Sharing = reader.GetString(4),
        ServerVersion = reader.GetInt32(5),
        ServerContent = reader.IsDBNull(6) ? null : reader.GetString(6),
        IsDeleted = reader.GetInt32(7) != 0,
    };

    /// <summary>
    /// Finds what a version of a list held.
    /// </summary>
    private static async Task<string?> RecallAsync(
        DbTransaction transaction,
        string scope,
        string id,
        int version,
        CancellationToken cancellationToken)
    {
        string? content = null;

        await SqlListRepository.QueryAsync(
            transaction.Connection!,
            transaction,
            "SELECT content FROM history WHERE scope = @scope AND id = @id AND version = @version;",
            reader => content = reader.GetString(0),
            cancellationToken,
            ("@scope", scope),
            ("@id", id),
            ("@version", version)).ConfigureAwait(false);

        return content;
    }

    /// <summary>
    /// Writes a row in the place of another one, and remembers what the list held if that changed.
    /// </summary>
    private static async Task ReplaceAsync(
        DbTransaction transaction,
        string scope,
        Row? before,
        Row row,
        CancellationToken cancellationToken)
    {
        await WriteAsync(transaction, scope, row, cancellationToken).ConfigureAwait(false);

        if (before is null || before.Version == row.Version)
        {
            return;
        }

        await ExecuteAsync(
            transaction,
            "INSERT INTO history (scope, id, version, content) VALUES (@scope, @id, @version, @content);",
            cancellationToken,
            ("@scope", scope),
            ("@id", row.Id),
            ("@version", before.Version),
            ("@content", before.Content)).ConfigureAwait(false);
        await ExecuteAsync(
            transaction,
            "DELETE FROM history WHERE scope = @scope AND id = @id AND version < @oldest;",
            cancellationToken,
            ("@scope", scope),
            ("@id", row.Id),
            ("@oldest", row.Version - Remembered)).ConfigureAwait(false);
    }

    private static Task<int> WriteAsync(
        DbTransaction transaction,
        string scope,
        Row row,
        CancellationToken cancellationToken)
        => ExecuteAsync(
            transaction,
            $"""
            INSERT INTO lists (scope, {Columns})
            VALUES (@scope, @id, @kind, @version, @content, @sharing, @server_version, @server_content, @deleted)
            ON CONFLICT (scope, id) DO UPDATE SET
                version = excluded.version,
                content = excluded.content,
                sharing = excluded.sharing,
                server_version = excluded.server_version,
                server_content = excluded.server_content,
                deleted = excluded.deleted;
            """,
            cancellationToken,
            ("@scope", scope),
            ("@id", row.Id),
            ("@kind", SqlListRepository.KindName(row.Kind)),
            ("@version", row.Version),
            ("@content", row.Content),
            ("@sharing", row.Sharing),
            ("@server_version", row.ServerVersion),
            ("@server_content", row.ServerContent ?? (object)DBNull.Value),
            ("@deleted", row.IsDeleted ? 1 : 0));

    private static Task<int> RemoveAsync(
        DbTransaction transaction,
        string scope,
        string id,
        CancellationToken cancellationToken)
        => ExecuteAsync(
            transaction,
            "DELETE FROM lists WHERE scope = @scope AND id = @id;",
            cancellationToken,
            ("@scope", scope),
            ("@id", id));

    private static Task<int> ExecuteAsync(
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
        => SqlListRepository.ExecuteAsync(transaction.Connection!, transaction, sql, cancellationToken, parameters);

    private Task<T> InTransactionAsync<T>(
        Func<DbTransaction, CancellationToken, Task<T>> work,
        CancellationToken cancellationToken)
        => _database.UseAsync(
            async (connection, token) =>
            {
                DbTransaction transaction = await connection.BeginTransactionAsync(token).ConfigureAwait(false);

                await using (transaction.ConfigureAwait(false))
                {
                    T result = await work(transaction, token).ConfigureAwait(false);
                    await transaction.CommitAsync(token).ConfigureAwait(false);

                    return result;
                }
            },
            cancellationToken);

    /// <summary>
    /// One row of the table of the lists, its contents as they are written.
    /// </summary>
    private sealed record Row
    {
        public required string Id { get; init; }

        public required ListKind Kind { get; init; }

        public required int Version { get; init; }

        public required string Content { get; init; }

        public string Sharing { get; init; } = "";

        public int ServerVersion { get; init; }

        public string? ServerContent { get; init; }

        public bool IsDeleted { get; init; }

        public bool IsPending => IsDeleted || Content != ServerContent;

        /// <summary>
        /// Gives the list another content, at the next version, unless it is the one it has.
        /// </summary>
        public Row With(string content)
            => content == Content ? this : this with { Version = Version + 1, Content = content };

        public CopiedList ToList() => new(
            Id,
            Kind,
            KeptList.Read(Content),
            Version,
            KeptSharing.Read(Sharing),
            ServerContent is null ? null : KeptList.Read(ServerContent),
            ServerVersion,
            IsDeleted);
    }
}
