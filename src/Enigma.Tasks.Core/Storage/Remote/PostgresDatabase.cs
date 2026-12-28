using System;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Sqlite;
using Npgsql;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// The PostgreSQL server of the saved connection, and the tables a script made there.
/// </summary>
/// <remarks>
/// <para>
/// The application never creates the tables: the user it connects as may not be allowed to. It checks that
/// they are there, at the version it knows, before it first uses a saved connection.
/// </para>
/// <para>
/// Connections are not pooled: an idle one would keep a Neon compute awake, and the password in memory.
/// </para>
/// </remarks>
public sealed class PostgresDatabase : IListDatabase
{
    private readonly IRemoteDatabaseService _remote;

    /// <summary>
    /// The connection whose tables were found to be right; a reference, so read and written whole.
    /// </summary>
    private volatile RemoteDatabaseSettings? _checked;

    /// <summary>
    /// Initialises a new instance. Nothing is opened yet.
    /// </summary>
    /// <param name="remote">The saved connection and its password.</param>
    public PostgresDatabase(IRemoteDatabaseService remote)
    {
        ArgumentNullException.ThrowIfNull(remote);
        _remote = remote;
    }

    /// <inheritdoc />
    public string UserName
        => _remote.Current?.ProfileName is { } name && Profiles.Check(name) is null
            ? name
            : throw new ListStorageException(CoreText.NameNeeded);

    /// <inheritdoc />
    /// <remarks>The saved connection, which has the person's name in it.</remarks>
    public object? UserScope => _remote.Current;

    /// <inheritdoc />
    public async Task<T> UseAsync<T>(
        Func<DbConnection, CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        RemoteDatabaseSettings? settings = _remote.Current;
        string connectionString = await _remote.GetConnectionStringAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new ListStorageException(CoreText.RemoteNotReady);

        try
        {
            NpgsqlConnection connection = Create(connectionString);

            await using (connection.ConfigureAwait(false))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                if (settings is null || settings != _checked)
                {
                    await CheckSchemaAsync(connection, cancellationToken).ConfigureAwait(false);
                    _checked = settings;
                }

                return await work(connection, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is not ListStorageException
            && exception is NpgsqlException or TimeoutException or SocketException or IOException or AuthenticationException)
        {
            // A connection torn down by the caller's cancellation can surface as any of these.
            cancellationToken.ThrowIfCancellationRequested();

            throw Translate(exception);
        }
    }

    /// <summary>
    /// Says what the engine's failure means to the user. The sentence never holds the connection string.
    /// </summary>
    /// <param name="exception">What was thrown.</param>
    /// <returns>The exception to throw instead.</returns>
    internal static ListStorageException Translate(Exception exception)
    {
        string message = PostgresConnectionTester.Describe(exception).Message;

        return FindAnswer(exception) switch
        {
            // Nothing came back from the server, unless the parameters could not even be used.
            null => exception is ArgumentException
                ? new ListStorageException(message, exception)
                : new ServerUnavailableException(message, exception),

            // Values it cannot hold, and constraints.
            ['2', '2' or '3', ..] => new ListRefusedException(message, exception),

            // It is too busy, starting or stopping.
            ['0', '8', ..] or ['4', '0', ..] or ['5', '3' or '7', ..]
                => new ServerUnavailableException(message, exception),
            _ => new ListStorageException(message, exception),
        };
    }

    /// <summary>
    /// Finds the server's own answer behind an exception.
    /// </summary>
    /// <returns>Its SQLSTATE, or <see langword="null"/> when it did not answer.</returns>
    private static string? FindAnswer(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException answer)
            {
                return answer.SqlState;
            }
        }

        return null;
    }

    /// <summary>
    /// Makes the connection, unpooled whatever the saved parameters say.
    /// </summary>
    private static NpgsqlConnection Create(string connectionString)
    {
        try
        {
            // No pool: see the remarks of the class. The operations are seconds apart, and one connection each.
            return new NpgsqlConnection(new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString);
        }
        catch (ArgumentException exception)
        {
            // Parameters that are each valid can still contradict one another, or the lack of a pool.
            throw Translate(exception);
        }
    }

    /// <summary>
    /// Makes sure the tables are there, at the version this application reads and writes.
    /// </summary>
    private static async Task CheckSchemaAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        object? found;

        try
        {
            NpgsqlCommand command = connection.CreateCommand();

            await using (command.ConfigureAwait(false))
            {
                command.CommandText = "SELECT version FROM schema_version;";
                found = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            found = null;
        }

        if (CheckVersion(found is null ? null : Convert.ToInt32(found, CultureInfo.InvariantCulture)) is { } problem)
        {
            throw new ListStorageException(problem);
        }
    }

    /// <summary>
    /// Says what is wrong with the version of a database's tables.
    /// </summary>
    /// <param name="version">The version found, or <see langword="null"/> when there is none.</param>
    /// <returns>A sentence ready to show, or <see langword="null"/> when the tables can be used.</returns>
    internal static string? CheckVersion(int? version) => version switch
    {
        null => CoreText.TablesMissing,
        SqliteDatabase.SchemaVersion => null,
        _ => CoreText.TablesOfAnotherVersion(version.Value, SqliteDatabase.SchemaVersion),
    };
}
