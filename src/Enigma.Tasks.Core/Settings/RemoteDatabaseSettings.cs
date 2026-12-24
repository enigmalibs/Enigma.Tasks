namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// How to reach the remote PostgreSQL database, without its password.
/// </summary>
/// <remarks>
/// The settings file is plain text in a folder that gets backed up, so there is no password member
/// here on purpose: the password goes to the system's protected storage.
/// </remarks>
public sealed record RemoteDatabaseSettings
{
    /// <summary>
    /// The port PostgreSQL listens on unless told otherwise.
    /// </summary>
    public const int DefaultPort = 5432;

    /// <summary>
    /// Gets the name the person goes by on that database: it tells their lists from other people's.
    /// </summary>
    public string ProfileName { get; init; } = "";

    /// <summary>
    /// Gets the server's host name.
    /// </summary>
    public string Host { get; init; } = "";

    /// <summary>
    /// Gets the server's port.
    /// </summary>
    public int Port { get; init; } = DefaultPort;

    /// <summary>
    /// Gets the database's name.
    /// </summary>
    public string Database { get; init; } = "";

    /// <summary>
    /// Gets the user name.
    /// </summary>
    public string Username { get; init; } = "";

    /// <summary>
    /// Gets further parameters, in Npgsql's <c>Key=Value;</c> syntax.
    /// </summary>
    public string? Parameters { get; init; }

    /// <summary>
    /// Gets a value indicating whether the password is in the system's protected storage.
    /// </summary>
    public bool PasswordSaved { get; init; }
}
