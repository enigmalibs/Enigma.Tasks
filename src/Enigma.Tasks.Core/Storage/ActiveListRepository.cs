using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The <see cref="IListRepository"/> of whichever database the settings name.
/// </summary>
/// <remarks>
/// The setting is read at each call, so a change of it takes effect at once. Lists read from one database
/// must be forgotten before the other one is used: their identities mean nothing there.
/// </remarks>
public sealed class ActiveListRepository : IListRepository
{
    private readonly ISettingsService _settings;
    private readonly IListRepository _local;
    private readonly IListRepository _remote;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which database is in use.</param>
    /// <param name="local">The file on this device.</param>
    /// <param name="remote">The server.</param>
    public ActiveListRepository(ISettingsService settings, IListRepository local, IListRepository remote)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(remote);

        _settings = settings;
        _local = local;
        _remote = remote;
    }

    private IListRepository Active => _settings.Current.Database == DatabaseKind.Remote ? _remote : _local;

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredList>> GetAllAsync(ListKind kind, CancellationToken cancellationToken = default)
        => Active.GetAllAsync(kind, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<StoredList>?> GetKeptAsync(ListKind kind, CancellationToken cancellationToken = default)
        => Active.GetKeptAsync(kind, cancellationToken);

    /// <inheritdoc />
    public Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default)
        => Active.InsertAsync(id, kind, list, cancellationToken);

    /// <inheritdoc />
    public Task<UpdateResult> UpdateAsync(string id, TaskList list, int version, CancellationToken cancellationToken = default)
        => Active.UpdateAsync(id, list, version, cancellationToken);

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        => Active.DeleteAsync(id, cancellationToken);

    /// <inheritdoc />
    public Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)
        => Active.ShareAsync(id, userName, cancellationToken);

    /// <inheritdoc />
    public Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)
        => Active.StopSharingAsync(id, cancellationToken);
}
