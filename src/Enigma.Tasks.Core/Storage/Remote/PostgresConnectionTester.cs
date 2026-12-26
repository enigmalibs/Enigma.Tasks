using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;
using Npgsql;
using Enigma.Tasks.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// Tries a connection to a PostgreSQL server.
/// </summary>
public sealed class PostgresConnectionTester : IRemoteConnectionTester
{
    private readonly ILogger<PostgresConnectionTester> _logger;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="logger">Keeps what a message does not say.</param>
    public PostgresConnectionTester(ILogger<PostgresConnectionTester> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
    }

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
                    CoreText.Connected(connection.PostgreSqlVersion.ToString()));
            }
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or SocketException
            or IOException or AuthenticationException or ArgumentException)
        {
            // A connection attempt torn down by the caller's cancellation can surface as any of these.
            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogFailure(exception, "Testing a connection");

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
                        CoreText.NotSecure(current.Message));

                case TimeoutException:
                    return new RemoteConnectionResult(
                        RemoteConnectionFailure.TimedOut,
                        CoreText.TimedOut);

                case SocketException:
                    return new RemoteConnectionResult(
                        RemoteConnectionFailure.Unreachable,
                        CoreText.Unreachable);
            }
        }

        return new RemoteConnectionResult(
            RemoteConnectionFailure.Other,
            CoreText.ConnectionFailed(exception.Message));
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
                RemoteConnectionFailure.Rejected => CoreText.Rejected,
                RemoteConnectionFailure.DatabaseNotFound => CoreText.DatabaseNotFound,
                _ => CoreText.ServerAnswered(serverMessage),
            });
}
