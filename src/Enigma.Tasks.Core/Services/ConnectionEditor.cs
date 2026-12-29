using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Storage.Remote;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Changes the connection to the remote database, and keeps what is on screen right when that database is the
/// one in use.
/// </summary>
/// <remarks>
/// What was typed so far belongs to the database that is about to be replaced: it is saved there first, or kept for
/// it. Nothing is sent while the connection changes. It lives on the user interface's thread, hence the explicit
/// <c>ConfigureAwait(true)</c>.
/// </remarks>
public sealed class ConnectionEditor
{
    private readonly IRemoteDatabaseService _remote;
    private readonly IDatabaseSwitcher _switcher;
    private readonly ServerSync _sync;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="remote">Keeps the connection.</param>
    /// <param name="switcher">Says which database is in use, and reads it again.</param>
    /// <param name="sync">Talks to the server, except while the connection changes.</param>
    public ConnectionEditor(IRemoteDatabaseService remote, IDatabaseSwitcher switcher, ServerSync sync)
    {
        ArgumentNullException.ThrowIfNull(remote);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(sync);

        _remote = remote;
        _switcher = switcher;
        _sync = sync;
    }

    /// <summary>
    /// Gets the saved connection, or <see langword="null"/> when none is set up.
    /// </summary>
    public RemoteDatabaseSettings? Current => _remote.Current;

    private bool IsInUse => _switcher.Current == DatabaseKind.Remote;

    /// <summary>
    /// Tries a connection out, saving nothing.
    /// </summary>
    /// <param name="settings">The connection.</param>
    /// <param name="password">The password, or empty for the one already known.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>How it went.</returns>
    public Task<RemoteConnectionResult> TestAsync(
        RemoteDatabaseSettings settings,
        string? password,
        CancellationToken cancellationToken = default)
        => _remote.TestAsync(settings, password, cancellationToken);

    /// <summary>
    /// Saves a connection, and reads the lists again when it is the one in use.
    /// </summary>
    /// <param name="settings">The connection.</param>
    /// <param name="password">The password, or empty for the one already known.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>What was saved, and why the lists could not be read if they could not.</returns>
    /// <exception cref="System.IO.IOException">The settings file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The settings file could not be written.</exception>
    public async Task<RemoteSaveResult> SaveAsync(
        RemoteDatabaseSettings settings,
        string? password,
        CancellationToken cancellationToken = default)
    {
        if (IsInUse)
        {
            await _switcher.FlushAsync(cancellationToken).ConfigureAwait(true);
        }

        RemoteSaveResult result;

        using (await _sync.SuspendAsync(cancellationToken).ConfigureAwait(true))
        {
            result = await _remote.SaveAsync(settings, password, cancellationToken).ConfigureAwait(true);
        }

        return result.Saved && IsInUse
            ? result with { Unread = await _switcher.ReloadAsync(cancellationToken).ConfigureAwait(true) }
            : result;
    }

    /// <summary>
    /// Forgets the connection, its password and the copy of its lists, but for what was never sent. When it is the one
    /// in use, no list is left on screen.
    /// </summary>
    /// <param name="cancellationToken">Cancels the removal.</param>
    /// <returns>A task that completes once both are gone.</returns>
    /// <exception cref="Security.SecretStoreException">
    /// The saved password could not be deleted. The connection is as it was, so the removal can be tried again.
    /// </exception>
    /// <exception cref="System.IO.IOException">The settings file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The settings file could not be written.</exception>
    public async Task RemoveAsync(CancellationToken cancellationToken = default)
    {
        if (IsInUse)
        {
            await _switcher.FlushAsync(cancellationToken).ConfigureAwait(true);
        }

        using (await _sync.SuspendAsync(cancellationToken).ConfigureAwait(true))
        {
            await _remote.RemoveAsync(cancellationToken).ConfigureAwait(true);
            await _sync.ForgetAsync().ConfigureAwait(true);
        }

        if (IsInUse)
        {
            // It fails, for want of a connection, and leaves no lists: that is what was asked for.
            await _switcher.ReloadAsync(cancellationToken).ConfigureAwait(true);
        }
    }
}
