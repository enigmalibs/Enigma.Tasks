namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// Why a connection test failed.
/// </summary>
public enum RemoteConnectionFailure
{
    /// <summary>It did not fail.</summary>
    None,

    /// <summary>The settings are incomplete or wrong; nothing was sent.</summary>
    InvalidSettings,

    /// <summary>No password is known for this server; nothing was sent.</summary>
    PasswordRequired,

    /// <summary>No server answers at that address.</summary>
    Unreachable,

    /// <summary>The server did not answer in time.</summary>
    TimedOut,

    /// <summary>The connection could not be encrypted, or the server's certificate is not its own.</summary>
    NotSecure,

    /// <summary>The server refused the user name or the password.</summary>
    Rejected,

    /// <summary>The server has no such database.</summary>
    DatabaseNotFound,

    /// <summary>Anything else.</summary>
    Other,
}
