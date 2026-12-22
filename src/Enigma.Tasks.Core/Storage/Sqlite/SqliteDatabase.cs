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
/// The schema is created, or brought up to date, the first time a connection is asked for. Its version
/// is SQLite's own <c>user_version</c>; a file written by a newer version of the application is refused
/// rather than half-understood.
/// </para>
/// <para>
/// Connections are not pooled. Opening one costs well under a millisecond, writes are seconds apart, and
/// a pool would keep the file open — locked, on Windows — for as long as the application runs.
/// </para>
/// </remarks>
public sealed class SqliteDatabase
{
    /// <summary>
    /// The scripts that build the schema; the script at index <c>n</c> takes version <c>n</c> to
    /// <c>n + 1</c>. A script that has shipped is never edited: a change is a new script.
    /// </summary>
    private static readonly string[] Migrations =
    [
        """
        CREATE TABLE lists (
            id   TEXT NOT NULL PRIMARY KEY,
            kind TEXT NOT NULL CHECK (kind IN ('list', 'catalog')),
            name TEXT NOT NULL
        );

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
        """,
    ];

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

            using SqliteConnection connection = Open();

            // Immediate: a second instance starting at the same moment waits here, then finds the schema
            // already at its version instead of creating it twice.
            using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);

            int version = ReadVersion(connection, transaction);

            if (version > Migrations.Length)
            {
                throw new ListStorageException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"The database \"{Path}\" was written by a newer version of the application (schema {version}; this one reads up to {Migrations.Length})."));
            }

            for (int step = version; step < Migrations.Length; step++)
            {
                using SqliteCommand migrate = connection.CreateCommand();
                migrate.Transaction = transaction;
                migrate.CommandText = Migrations[step] + string.Create(
                    CultureInfo.InvariantCulture,
                    $"\nPRAGMA user_version = {step + 1};");
                migrate.ExecuteNonQuery();
            }

            transaction.Commit();
            _ready = true;
        }
    }

    private static int ReadVersion(SqliteConnection connection, SqliteTransaction transaction)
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
