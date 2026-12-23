using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Microsoft.Data.Sqlite;

namespace Enigma.Tasks.Core.Storage.Sqlite;

/// <summary>
/// The SQLite file, and the schema in it.
/// </summary>
/// <remarks>
/// <para>
/// The schema is created the first time a connection is asked for, by one script. Its version is SQLite's
/// own <c>user_version</c>. A file at an earlier version is not converted: it is set aside, under another
/// name in the same folder, and a new one is started. A file written by a newer version of the application
/// is refused rather than half-understood.
/// </para>
/// <para>
/// Connections are not pooled. Opening one costs well under a millisecond, writes are seconds apart, and
/// a pool would keep the file open — locked, on Windows — for as long as the application runs.
/// </para>
/// </remarks>
public sealed class SqliteDatabase
{
    /// <summary>
    /// The version <see cref="Schema"/> builds, and the only one this application reads and writes. A
    /// change to the schema is a new version.
    /// </summary>
    internal const int SchemaVersion = 2;

    /// <summary>
    /// What an empty file is given. The PostgreSQL script holds the same tables: change them together.
    /// </summary>
    private const string Schema =
        """
        -- Who the lists belong to. The key is the name as it is compared: trimmed and in lower case.
        CREATE TABLE users (
            id       TEXT NOT NULL PRIMARY KEY,
            name     TEXT NOT NULL,
            name_key TEXT NOT NULL UNIQUE
        );

        CREATE TABLE lists (
            id       TEXT    NOT NULL PRIMARY KEY,
            kind     TEXT    NOT NULL CHECK (kind IN ('list', 'catalog')),
            name     TEXT    NOT NULL,
            owner_id TEXT    NOT NULL REFERENCES users (id) ON DELETE CASCADE,
            version  INTEGER NOT NULL
        );

        CREATE INDEX ix_lists_owner ON lists (owner_id);

        -- Who else sees a list, its owner aside.
        CREATE TABLE list_members (
            list_id TEXT NOT NULL REFERENCES lists (id) ON DELETE CASCADE,
            user_id TEXT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
            PRIMARY KEY (list_id, user_id)
        );

        CREATE INDEX ix_list_members_user ON list_members (user_id);

        CREATE TABLE categories (
            list_id  TEXT    NOT NULL REFERENCES lists (id) ON DELETE CASCADE,
            id       TEXT    NOT NULL,
            position INTEGER NOT NULL,
            name     TEXT    NOT NULL,
            PRIMARY KEY (list_id, id)
        );

        CREATE TABLE items (
            list_id     TEXT    NOT NULL,
            id          TEXT    NOT NULL,
            category_id TEXT    NOT NULL,
            position    INTEGER NOT NULL,
            text        TEXT    NOT NULL,
            done        INTEGER NOT NULL CHECK (done IN (0, 1)),
            PRIMARY KEY (list_id, id),
            FOREIGN KEY (list_id, category_id) REFERENCES categories (list_id, id) ON DELETE CASCADE
        );

        CREATE INDEX ix_items_category ON items (list_id, category_id);

        -- What the one-time import of the JSON files has already dealt with. An empty file name is the
        -- folder itself: it is finished with. The list may have been deleted since, hence no reference.
        CREATE TABLE legacy_imports (
            kind    TEXT NOT NULL,
            file    TEXT NOT NULL,
            list_id TEXT NOT NULL,
            PRIMARY KEY (kind, file)
        );
        """;

    /// <summary>
    /// How many files of one earlier version are kept beside the database before giving up on a name.
    /// </summary>
    private const int MaxSetAside = 99;

    private readonly Lock _gate = new();
    private readonly string _connectionString;
    private bool _ready;

    /// <summary>
    /// Initialises a new instance. Nothing is opened or created yet.
    /// </summary>
    /// <param name="path">The database file.</param>
    public SqliteDatabase(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Path = path;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
            Pooling = false,

            // How long a statement waits for another process's write to finish before giving up.
            DefaultTimeout = 5,
        }.ToString();
    }

    /// <summary>
    /// Gets the database file.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets where this run moved the file an earlier version of the application made, or
    /// <see langword="null"/> when there was none to move.
    /// </summary>
    public string? SetAsidePath { get; private set; }

    /// <summary>
    /// Does something with an open connection, translating the engine's failures.
    /// </summary>
    /// <typeparam name="T">What it produces.</typeparam>
    /// <param name="work">What to do; the connection is closed when it returns.</param>
    /// <returns>What <paramref name="work"/> returned.</returns>
    /// <exception cref="ListStorageException">The engine failed, or the file is not usable.</exception>
    internal T Use<T>(Func<SqliteConnection, T> work)
    {
        try
        {
            EnsureReady();

            using SqliteConnection connection = Open();

            return work(connection);
        }
        catch (SqliteException exception)
        {
            throw new ListStorageException(Describe(exception), exception);
        }
    }

    private SqliteConnection Open()
    {
        SqliteConnection connection = new(_connectionString);

        try
        {
            connection.Open();
        }
        catch
        {
            connection.Dispose();
            throw;
        }

        return connection;
    }

    private void EnsureReady()
    {
        lock (_gate)
        {
            if (_ready)
            {
                return;
            }

            if (System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path)) is { Length: > 0 } folder)
            {
                Directory.CreateDirectory(folder);
            }

            int found = ReadVersion();

            if (found > SchemaVersion)
            {
                throw new ListStorageException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"The database \"{Path}\" was written by a newer version of the application (schema {found}; this one reads up to {SchemaVersion})."));
            }

            if (found is > 0 and < SchemaVersion)
            {
                SetAsidePath = SetAside(found);
            }

            using SqliteConnection connection = Open();

            // Immediate: a second instance starting at the same moment waits here, then finds the schema
            // already there instead of creating it twice.
            using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);

            if (ReadVersion(connection, transaction) == 0)
            {
                using SqliteCommand create = connection.CreateCommand();
                create.Transaction = transaction;
                create.CommandText = Schema + string.Create(
                    CultureInfo.InvariantCulture,
                    $"\nPRAGMA user_version = {SchemaVersion};");
                create.ExecuteNonQuery();
            }

            transaction.Commit();
            _ready = true;
        }
    }

    /// <summary>
    /// Moves an earlier version's file out of the way, keeping it in its folder.
    /// </summary>
    /// <param name="version">The version of its schema.</param>
    /// <returns>Where the file is now.</returns>
    /// <exception cref="ListStorageException">It could not be moved.</exception>
    private string SetAside(int version)
    {
        string folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path)) ?? string.Empty;
        string name = System.IO.Path.GetFileNameWithoutExtension(Path);
        string extension = System.IO.Path.GetExtension(Path);

        try
        {
            for (int attempt = 1; ; attempt++)
            {
                string suffix = attempt == 1
                    ? string.Create(CultureInfo.InvariantCulture, $".v{version}")
                    : string.Create(CultureInfo.InvariantCulture, $".v{version}-{attempt}");
                string destination = System.IO.Path.Combine(folder, name + suffix + extension);

                // On the last name the move itself says that it is taken.
                if (attempt == MaxSetAside || !System.IO.Path.Exists(destination))
                {
                    File.Move(Path, destination);

                    return destination;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ListStorageException(
                $"The database \"{Path}\" was made by an earlier version and could not be set aside: {exception.Message}",
                exception);
        }
    }

    /// <summary>
    /// Reads the version of the file's schema, 0 when it has none, on a connection closed before anything
    /// is done about it: a file that is open cannot be moved everywhere.
    /// </summary>
    /// <returns>The version.</returns>
    private int ReadVersion()
    {
        using SqliteConnection connection = Open();

        return ReadVersion(connection, null);
    }

    private static int ReadVersion(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version;";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private string Describe(SqliteException exception)
        => exception.SqliteErrorCode switch
        {
            SQLitePCL.raw.SQLITE_NOTADB => $"\"{Path}\" is not a database this application can read.",
            SQLitePCL.raw.SQLITE_BUSY or SQLitePCL.raw.SQLITE_LOCKED
                => $"The database \"{Path}\" is in use by another program.",
            _ => $"The database \"{Path}\" could not be used: {exception.Message}",
        };
}
