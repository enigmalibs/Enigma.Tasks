using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// The application's one connection to a remote database: its settings, its password, and whether it works.
/// </summary>
/// <remarks>
/// Where a password is asked for, an empty one means "the one already known". It is only used for the
/// host, the port and the user name it was entered for, over a connection at least as well protected: a
/// password is never sent to a server it was not entered for, whatever the settings file says.
/// </remarks>
public interface IRemoteDatabaseService
{
    /// <summary>
    /// Gets the saved connection, or <see langword="null"/> when none is set up.
    /// </summary>
    RemoteDatabaseSettings? Current { get; }

    /// <summary>
    /// Gets a value indicating whether this system can keep a password between runs.
    /// </summary>
    bool RemembersPasswords { get; }

    /// <summary>
    /// Saves a connection, and its password where the system protects it.
    /// </summary>
    /// <param name="settings">The connection; its <see cref="RemoteDatabaseSettings.PasswordSaved"/> is ignored.</param>
    /// <param name="password">The password, or empty for the one already known.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>What was saved.</returns>
    /// <exception cref="System.IO.IOException">The settings file could not be written.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The settings file could not be written.</exception>
    Task<RemoteSaveResult> SaveAsync(
        RemoteDatabaseSettings settings,
        string? password,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tries a connection out, saving nothing.
    /// </summary>
    /// <param name="settings">The connection.</param>
    /// <param name="password">The password, or empty for the one already known.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>How it went.</returns>
    Task<RemoteConnectionResult> TestAsync(
        RemoteDatabaseSettings settings,
        string? password,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets the connection and its password, the password first.
    /// </summary>
    /// <param name="cancellationToken">Cancels the removal.</param>
    /// <returns>A task that completes once both are gone.</returns>
    /// <exception cref="Security.SecretStoreException">
    /// The saved password could not be deleted. The connection is as it was, so the removal can be tried again.
    /// </exception>
    /// <exception cref="System.IO.IOException">The settings file could not be written.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The settings file could not be written.</exception>
    Task RemoveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the saved connection as the string Npgsql reads.
    /// </summary>
    /// <param name="cancellationToken">Cancels reading the password.</param>
    /// <returns>
    /// The string, which holds the password, or <see langword="null"/> when no connection is set up or
    /// its password has to be entered again.
    /// </returns>
    Task<string?> GetConnectionStringAsync(CancellationToken cancellationToken = default);
}
