using System;
using System.Text.Json;
using Enigma.Tasks.Core.Settings;
using Npgsql;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// A password, with the server it was entered for.
/// </summary>
/// <remarks>
/// Both are kept together in the protected storage: the settings file, which anybody can edit, is not
/// trusted to say which server a password belongs to.
/// </remarks>
internal sealed record ServerPassword
{
    /// <summary>
    /// Gets the server's host name.
    /// </summary>
    public required string Host { get; init; }

    /// <summary>
    /// Gets the server's port.
    /// </summary>
    public required int Port { get; init; }

    /// <summary>
    /// Gets the user name.
    /// </summary>
    public required string Username { get; init; }

    /// <summary>
    /// Gets how the connection was protected when the password was entered.
    /// </summary>
    public required SslMode SslMode { get; init; }

    /// <summary>
    /// Gets the password.
    /// </summary>
    public required string Password { get; init; }

    /// <summary>
    /// Binds a password to a server.
    /// </summary>
    /// <param name="server">The connection; <see cref="PostgresConnectionString.Check"/> finds nothing wrong with it.</param>
    /// <param name="password">Its password.</param>
    /// <returns>Both.</returns>
    public static ServerPassword For(RemoteDatabaseSettings server, string password) => new()
    {
        Host = server.Host,
        Port = server.Port,
        Username = server.Username,
        SslMode = PostgresConnectionString.EffectiveSslMode(server),
        Password = password,
    };

    /// <summary>
    /// Reads what <see cref="Serialize"/> wrote.
    /// </summary>
    /// <param name="text">The text, if there is any.</param>
    /// <returns>The password and its server, or <see langword="null"/> when the text is anything else.</returns>
    public static ServerPassword? Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(text, ServerPasswordJsonContext.Default.ServerPassword);
        }
        catch (JsonException)
        {
            // Such as the bare password an earlier build kept: nothing says which server it is for.
            return null;
        }
    }

    /// <summary>
    /// Writes both as one line of text, for the protected storage only.
    /// </summary>
    /// <returns>The text, which holds the password.</returns>
    public string Serialize() => JsonSerializer.Serialize(this, ServerPasswordJsonContext.Default.ServerPassword);

    /// <summary>
    /// Tells whether the password may be sent over a connection.
    /// </summary>
    /// <param name="server">The connection; <see cref="PostgresConnectionString.Check"/> finds nothing wrong with it.</param>
    /// <returns>
    /// <see langword="true"/> for the same host, port and user name, protected at least as well as when
    /// the password was entered.
    /// </returns>
    public bool MayBeSentTo(RemoteDatabaseSettings server)
        => string.Equals(Host, server.Host, StringComparison.OrdinalIgnoreCase) &&
            Port == server.Port &&
            string.Equals(Username, server.Username, StringComparison.Ordinal) &&

            // Npgsql declares its modes from the weakest, Disable, to the strictest, VerifyFull.
            PostgresConnectionString.EffectiveSslMode(server) >= SslMode;

    /// <summary>
    /// Describes the server without the password, which a generated description would print.
    /// </summary>
    /// <returns>The user, the host and the port.</returns>
    public override string ToString() => $"{Username}@{Host}:{Port}";
}
