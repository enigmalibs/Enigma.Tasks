using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// Tries a connection to a PostgreSQL server.
/// </summary>
public sealed class PostgresConnectionTester : IRemoteConnectionTester
{
    /// <inheritdoc />
    public async Task<RemoteConnectionResult> TestAsync(
        string connectionString,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionString);

        try
        {
            // Unpooled: an idle pooled connection would keep a Neon compute awake.
            NpgsqlConnectionStringBuilder builder = new(connectionString) { Pooling = false };
            NpgsqlConnection connection = new(builder.ConnectionString);

            await using (connection.ConfigureAwait(false))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                return new RemoteConnectionResult(
                    RemoteConnectionFailure.None,
                    $"Connected to PostgreSQL {connection.PostgreSqlVersion}.");
            }
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or SocketException
            or IOException or AuthenticationException or ArgumentException)
        {
            // A connection attempt torn down by the caller's cancellation can surface as any of these.
            cancellationToken.ThrowIfCancellationRequested();

            return Describe(exception);
        }
    }

    /// <summary>
    /// Says what an exception means to the user.
    /// </summary>
    /// <param name="exception">What the connection attempt threw.</param>
    /// <returns>The failure and its sentence.</returns>
    internal static RemoteConnectionResult Describe(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case PostgresException postgres:
                    return Describe(Classify(postgres.SqlState), postgres.MessageText);

                case AuthenticationException:
                    return new RemoteConnectionResult(
                        RemoteConnectionFailure.NotSecure,
                        "The connection could not be secured: " + current.Message);

                case TimeoutException:
                    return new RemoteConnectionResult(
                        RemoteConnectionFailure.TimedOut,
                        "The server did not answer in time.");

                case SocketException:
                    return new RemoteConnectionResult(
                        RemoteConnectionFailure.Unreachable,
                        "The server could not be reached. Check the host name, the port and the network.");
            }
        }

        return new RemoteConnectionResult(
            RemoteConnectionFailure.Other,
            "The connection failed: " + exception.Message);
    }

    /// <summary>
    /// Says what a server's error code means here.
    /// </summary>
    /// <param name="sqlState">The five-character SQLSTATE.</param>
    /// <returns>The failure.</returns>
    internal static RemoteConnectionFailure Classify(string sqlState) => sqlState switch
    {
        PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification
            => RemoteConnectionFailure.Rejected,
        PostgresErrorCodes.InvalidCatalogName => RemoteConnectionFailure.DatabaseNotFound,
        _ => RemoteConnectionFailure.Other,
    };

    private static RemoteConnectionResult Describe(RemoteConnectionFailure failure, string serverMessage)
        => new(
            failure,
            failure switch
            {
                RemoteConnectionFailure.Rejected => "The server refused this user name or password.",
                RemoteConnectionFailure.DatabaseNotFound => "The server has no database of that name.",
                _ => "The server answered: " + serverMessage,
            });
}
