using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Settings;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// The remote database's <see cref="IListRepository"/>, which goes on working when the server does not answer.
/// </summary>
/// <remarks>
/// <para>
/// Everything is written to the <see cref="ServerCopy"/> first, then sent. Without an answer it stays there, and is sent
/// the next time the lists are read and the server answers. A read is answered from the copy, once it was brought
/// together with the server or once that failed: only <see cref="ServerStatus"/> tells which.
/// </para>
/// <para>
/// There is no copy to work from until the server gave the lists once. Until then, and without a usable connection,
/// this is the server's repository and nothing more.
/// </para>
/// </remarks>
public sealed class OfflineListRepository : IListRepository
{
    /// <summary>
    /// How long a change waits for the server's answer. It is safe in the copy by then, and the next one has to get there
    /// too: whoever ticks five things and closes the application expects five ticks.
    /// </summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromSeconds(2);

    private readonly IListRepository _server;
    private readonly ServerCopy _copy;
    private readonly ServerSync _sync;
    private readonly ServerStatus _status;
    private readonly ISettingsService _settings;
    private readonly TimeProvider _time;
    private readonly ILogger<OfflineListRepository> _logger;
    private readonly Lock _gate = new();

    /// <summary>
    /// What is still being sent although nobody waits for it any more.
    /// </summary>
    private Task _late = Task.CompletedTask;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="server">The server's own repository.</param>
    /// <param name="copy">What is kept of it here.</param>
    /// <param name="sync">Brings the two together.</param>
    /// <param name="status">Says whether the server answers.</param>
    /// <param name="settings">Say which connection is in use.</param>
    /// <param name="time">The clock.</param>
    /// <param name="logger">Keeps what happens to a change nobody waits for.</param>
    public OfflineListRepository(
        IListRepository server,
        ServerCopy copy,
        ServerSync sync,
        ServerStatus status,
        ISettingsService settings,
        TimeProvider time,
        ILogger<OfflineListRepository> logger)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);

        _server = server;
        _copy = copy;
        _sync = sync;
        _status = status;
        _settings = settings;
        _time = time;
        _logger = logger;
    }

    private string? Scope => ServerCopy.ScopeOf(_settings.Current.RemoteDatabase);

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredList>> GetAllAsync(ListKind kind, CancellationToken cancellationToken = default)
    {
        if (Scope is not { } scope)
        {
            return await _server.GetAllAsync(kind, cancellationToken).ConfigureAwait(false);
        }

        ListStorageException? failure = _status.RecentFailureOf(scope);

        if (failure is null)
        {
            try
            {
                await _sync.ExchangeAsync(scope, kind, cancellationToken).ConfigureAwait(false);
            }
            catch (ListStorageException exception) when (_status.FailureOf(scope) is not null)
            {
                failure = exception;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // The connection is changing: whoever changes it reads the lists again.
            }
        }

        return await _copy.ReadAsync(scope, kind, cancellationToken).ConfigureAwait(false)
            ?? throw failure ?? new ListStorageException(CoreText.RemoteNotReady);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredList>?> GetKeptAsync(ListKind kind, CancellationToken cancellationToken = default)
        => Scope is { } scope ? await _copy.ReadAsync(scope, kind, cancellationToken).ConfigureAwait(false) : null;

    /// <inheritdoc />
    public async Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(list);

        if (Scope is not { } scope)
        {
            await _server.InsertAsync(id, kind, list, cancellationToken).ConfigureAwait(false);

            return;
        }

        bool isComplete = await _copy.IsCompleteAsync(scope, kind, cancellationToken).ConfigureAwait(false);
        await _copy.AddAsync(scope, id, kind, list, cancellationToken).ConfigureAwait(false);

        try
        {
            // Without the others, it could not be shown again: then it is the server or nothing.
            await (isComplete
                ? DeliverAsync(scope, id, cancellationToken)
                : _sync.SendAsync(scope, id, evenOffline: true, cancellationToken)).ConfigureAwait(false);
        }
        catch
        {
            // Not cancelled: the caller is told that there is no such list.
            await _copy.RemoveAsync(scope, id, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<UpdateResult> UpdateAsync(
        string id,
        TaskList list,
        int version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(list);

        if (Scope is not { } scope)
        {
            return await _server.UpdateAsync(id, list, version, cancellationToken).ConfigureAwait(false);
        }

        UpdateResult kept = await _copy.SaveAsync(scope, id, list, version, cancellationToken).ConfigureAwait(false);

        if (kept is UpdateResult.Changed or UpdateResult.Gone)
        {
            return kept;
        }

        UpdateResult sent = await DeliverAsync(scope, id, cancellationToken).ConfigureAwait(false);

        return sent == UpdateResult.Saved ? kept : sent;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        if (Scope is not { } scope)
        {
            return await _server.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        }

        if (!await _copy.DeleteAsync(scope, id, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        await DeliverAsync(scope, id, cancellationToken).ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    /// <remarks>Only the server knows who else there is: this one cannot wait.</remarks>
    public Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)
        => Scope is { } scope
            ? NowAsync(scope, _sync.ShareAsync(scope, id, userName, cancellationToken))
            : _server.ShareAsync(id, userName, cancellationToken);

    /// <inheritdoc />
    /// <remarks>Only the server can take a list from others: this one cannot wait.</remarks>
    public Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)
        => Scope is { } scope
            ? NowAsync(scope, _sync.StopSharingAsync(scope, id, cancellationToken))
            : _server.StopSharingAsync(id, cancellationToken);

    /// <summary>
    /// Waits for the changes that are still being sent although nobody waited for them.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait, not the sending.</param>
    /// <returns>A task that completes once the server has them, or did not answer.</returns>
    internal Task FinishAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return _late.WaitAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Sends what was just written to the copy, and waits a moment for the server to have it.
    /// </summary>
    /// <returns>
    /// What the server made of it, or <see cref="UpdateResult.Saved"/> when it did not say: the copy has it.
    /// </returns>
    /// <exception cref="ListRefusedException">The server does not take this list.</exception>
    private async Task<UpdateResult> DeliverAsync(string scope, string id, CancellationToken cancellationToken)
    {
        if (_status.FailureOf(scope) is not null)
        {
            return UpdateResult.Saved;
        }

        Task<UpdateResult> sending = SendAsync(scope, id);

        try
        {
            // Behind one that is late, this one would be late too.
            return await sending
                .WaitAsync(IsLate ? TimeSpan.Zero : Patience, _time, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            // Of the wait. The sending goes on, and tells the log if there is something to tell.
            Follow(sending);

            return UpdateResult.Saved;
        }
    }

    private bool IsLate
    {
        get
        {
            lock (_gate)
            {
                return !_late.IsCompleted;
            }
        }
    }

    /// <summary>
    /// Sends one list, whatever becomes of who asked. A server that does not answer is no failure here.
    /// </summary>
    private async Task<UpdateResult> SendAsync(string scope, string id)
    {
        try
        {
            return await _sync.SendAsync(scope, id, evenOffline: false, CancellationToken.None).ConfigureAwait(false);
        }
        catch (ListStorageException exception)
            when (exception is not ListRefusedException && _status.FailureOf(scope) is not null)
        {
            return UpdateResult.Saved;
        }
        catch (OperationCanceledException)
        {
            // The connection is changing. What is in the copy waits for this one to be used again.
            return UpdateResult.Saved;
        }
    }

    private void Follow(Task sending)
    {
        lock (_gate)
        {
            _late = Task.WhenAll(_late, WatchAsync());
        }

        async Task WatchAsync()
        {
            try
            {
                await sending.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                // Whatever it is, the change is in the copy, and the next save of the list will meet it again.
                _logger.LogFailure(exception, "Sending a list");
            }
        }
    }

    /// <summary>
    /// Waits for something only the server can do.
    /// </summary>
    private async Task<T> NowAsync<T>(string scope, Task<T> answer)
    {
        try
        {
            return await answer.ConfigureAwait(false);
        }
        catch (ListStorageException exception) when (_status.FailureOf(scope) is not null)
        {
            throw new ListStorageException(CoreText.SharingNeedsServer(exception.Message), exception);
        }
    }
}
