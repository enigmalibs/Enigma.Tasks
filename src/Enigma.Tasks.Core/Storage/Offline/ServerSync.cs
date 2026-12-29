using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// Brings the <see cref="ServerCopy"/> and the server together: sends what changed here, takes what changed there, and
/// merges what changed on both sides.
/// </summary>
/// <remarks>
/// <para>
/// One conversation at a time: two of them would send the same change twice, or take a list that was read before the
/// other one saved it. The copy can be read and written meanwhile, and whatever changes in it is not lost.
/// </para>
/// <para>
/// Any of it can be interrupted, by the network or by the end of the process. What was not noted as sent is looked at
/// again the next time, starting from what the server has by then.
/// </para>
/// </remarks>
public sealed class ServerSync
{
    /// <summary>
    /// The key the server's own repository is registered under, the one that knows nothing of a copy.
    /// </summary>
    public const string ServerKey = "server";

    /// <summary>
    /// How many times the lists are read again because somebody saved one in between. What is left then waits for the
    /// next time.
    /// </summary>
    private const int MaxRounds = 3;

    private readonly IListRepository _server;
    private readonly ServerCopy _copy;
    private readonly ServerStatus _status;
    private readonly ISettingsService _settings;
    private readonly IFailureReporter _reporter;
    private readonly ILogger<ServerSync> _logger;
    private readonly SemaphoreSlim _conversation = new(1, 1);
    private readonly Lock _gate = new();
    private CancellationTokenSource? _current;
    private int _suspensions;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="server">The server's own repository.</param>
    /// <param name="copy">What is kept of it here.</param>
    /// <param name="status">Is told whether the server answers.</param>
    /// <param name="settings">Say which connection is in use.</param>
    /// <param name="reporter">Tells the user about a list that is gone.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public ServerSync(
        IListRepository server,
        ServerCopy copy,
        ServerStatus status,
        ISettingsService settings,
        IFailureReporter reporter,
        ILogger<ServerSync> logger)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(logger);

        _server = server;
        _copy = copy;
        _status = status;
        _settings = settings;
        _reporter = reporter;
        _logger = logger;
    }

    /// <summary>
    /// Keeps the server from being talked to, so that the connection can change: what is being sent to one database
    /// must not end up in another.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait for the current conversation, which is cut short.</param>
    /// <returns>What to dispose of once the connection has changed.</returns>
    internal async Task<IDisposable> SuspendAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _suspensions++;
            _current?.Cancel();
        }

        try
        {
            await _conversation.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            Resume();
            throw;
        }

        return new Suspension(this);
    }

    /// <summary>
    /// Brings the copy and the server together, for one kind of list.
    /// </summary>
    /// <param name="scope">Whose lists.</param>
    /// <param name="kind">Which kind.</param>
    /// <param name="cancellationToken">Cancels it; what was done until then stays done.</param>
    /// <returns>A task that completes once the copy has what the server has, and the server what the copy has.</returns>
    /// <exception cref="ListStorageException">The server gave no answer, or the copy could not be used.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled, or the connection changed.</exception>
    internal Task ExchangeAsync(string scope, ListKind kind, CancellationToken cancellationToken = default)
        => InConversationAsync(
            scope,
            async token =>
            {
                await ExchangeAsync(scope, kind, null, token).ConfigureAwait(false);

                // The server is back: whoever reads only the lists must not leave the catalogs waiting, and the other
                // way round.
                if (_status.FailureOf(scope) is not null)
                {
                    await ExchangePendingAsync(scope, kind, token).ConfigureAwait(false);
                }

                _status.Reset();

                // Now that these are here: until then, the former ones could still have been of use.
                await _copy.ForgetOthersAsync(scope, token).ConfigureAwait(false);

                return true;
            },
            cancellationToken);

    /// <summary>
    /// Sends what changed in one list, if anything did.
    /// </summary>
    /// <param name="scope">Whose list.</param>
    /// <param name="id">Which list.</param>
    /// <param name="evenOffline">Whether to ask a server that gave no answer the last time.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>
    /// <see cref="UpdateResult.Saved"/> when the server has what is here, <see cref="UpdateResult.Merged"/> when both now
    /// have something else, <see cref="UpdateResult.Gone"/> when the list is on neither side any more.
    /// </returns>
    /// <exception cref="ListRefusedException">The server does not take this list.</exception>
    /// <exception cref="ListStorageException">The server gave no answer, or the copy could not be used.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled, or the connection changed.</exception>
    internal Task<UpdateResult> SendAsync(
        string scope,
        string id,
        bool evenOffline,
        CancellationToken cancellationToken = default)
        => InConversationAsync(
            scope,
            token => !evenOffline && _status.FailureOf(scope) is { } failure
                ? throw failure
                : SendOneAsync(scope, id, token),
            cancellationToken);

    /// <summary>
    /// Drops what is kept of the server, but for what it was never sent. A copy that cannot be opened is left as it is.
    /// </summary>
    /// <returns>A task that completes once the copy is gone.</returns>
    internal async Task ForgetAsync()
    {
        try
        {
            await _copy.ForgetOthersAsync(null, CancellationToken.None).ConfigureAwait(false);
        }
        catch (ListStorageException exception)
        {
            _logger.LogFailure(exception, "Dropping the copy of the remote database");
        }
    }

    /// <summary>
    /// Gives another person a list, as it is here.
    /// </summary>
    /// <param name="scope">Whose list.</param>
    /// <param name="id">Which list.</param>
    /// <param name="userName">The other person's name.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>What became of it.</returns>
    /// <exception cref="ListStorageException">The server gave no answer, or the copy could not be used.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled, or the connection changed.</exception>
    internal Task<ShareResult> ShareAsync(
        string scope,
        string id,
        string userName,
        CancellationToken cancellationToken = default)
        => InConversationAsync(
            scope,
            async token =>
            {
                // It may have been made here a moment ago, and the server not know it.
                await SendOneAsync(scope, id, token).ConfigureAwait(false);
                ShareResult result = await AskAsync(scope, _server.ShareAsync(id, userName, token))
                    .ConfigureAwait(false);

                if (result.Sharing is { } sharing)
                {
                    await _copy.SetSharingAsync(scope, id, sharing, CancellationToken.None).ConfigureAwait(false);
                }

                return result;
            },
            cancellationToken);

    /// <summary>
    /// Takes a list back from everybody it is shared with.
    /// </summary>
    /// <param name="scope">Whose list.</param>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns><see langword="true"/> when nobody else has the list any more.</returns>
    /// <exception cref="ListStorageException">The server gave no answer, or the copy could not be used.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled, or the connection changed.</exception>
    internal Task<bool> StopSharingAsync(string scope, string id, CancellationToken cancellationToken = default)
        => InConversationAsync(
            scope,
            async token =>
            {
                if (!await AskAsync(scope, _server.StopSharingAsync(id, token)).ConfigureAwait(false))
                {
                    return false;
                }

                if (await _copy.FindAsync(scope, id, CancellationToken.None).ConfigureAwait(false) is { } list)
                {
                    await _copy
                        .SetSharingAsync(scope, id, list.Sharing with { Members = [] }, CancellationToken.None)
                        .ConfigureAwait(false);
                }

                return true;
            },
            cancellationToken);

    private async Task<UpdateResult> SendOneAsync(string scope, string id, CancellationToken cancellationToken)
    {
        if (await _copy.FindAsync(scope, id, cancellationToken).ConfigureAwait(false) is not { IsPending: true } mine)
        {
            return UpdateResult.Saved;
        }

        ListRefusedException? refusal = null;

        if (mine.IsDeleted)
        {
            await AskAsync(scope, _server.DeleteAsync(id, cancellationToken)).ConfigureAwait(false);
            await _copy.RemoveAsync(scope, id, CancellationToken.None).ConfigureAwait(false);

            return UpdateResult.Saved;
        }

        if (mine.ServerList is null)
        {
            try
            {
                await InsertAsync(scope, mine, cancellationToken).ConfigureAwait(false);

                return UpdateResult.Saved;
            }
            catch (ListRefusedException exception)
            {
                // The server may have it from an earlier time, whose answer was lost: what it has will tell.
                refusal = exception;
            }
        }
        else
        {
            switch (await AskAsync(scope, _server.UpdateAsync(id, mine.List, mine.ServerVersion, cancellationToken))
                .ConfigureAwait(false))
            {
                case UpdateResult.Saved:
                    await SettleAsync(scope, mine, mine.List, mine.ServerVersion + 1).ConfigureAwait(false);

                    return UpdateResult.Saved;

                case UpdateResult.Gone:
                    await _copy.RemoveAsync(scope, id, CancellationToken.None).ConfigureAwait(false);

                    return UpdateResult.Gone;
            }
        }

        await ExchangeAsync(scope, mine.Kind, id, cancellationToken).ConfigureAwait(false);

        return await _copy.FindAsync(scope, id, cancellationToken).ConfigureAwait(false) switch
        {
            null => UpdateResult.Gone,
            { ServerList: null } when refusal is not null => throw refusal,
            { } now => now.Version == mine.Version ? UpdateResult.Saved : UpdateResult.Merged,
        };
    }

    /// <summary>
    /// Brings the other kinds together too, those that have something to send.
    /// </summary>
    private async Task ExchangePendingAsync(string scope, ListKind done, CancellationToken cancellationToken)
    {
        foreach (ListKind kind in Enum.GetValues<ListKind>())
        {
            if (kind != done
                && (await _copy.ReadPendingAsync(scope, kind, cancellationToken).ConfigureAwait(false)).Count > 0)
            {
                await ExchangeAsync(scope, kind, null, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <param name="scope">Whose lists.</param>
    /// <param name="kind">Which kind.</param>
    /// <param name="awaited">The list whose fate the caller tells about, if there is one.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    private async Task ExchangeAsync(string scope, ListKind kind, string? awaited, CancellationToken cancellationToken)
    {
        for (int round = 1, left = 1; left > 0 && round <= MaxRounds; round++)
        {
            Dictionary<string, StoredList> lists = (await AskAsync(scope, _server.GetAllAsync(kind, cancellationToken))
                .ConfigureAwait(false)).ToDictionary(list => list.Id, StringComparer.Ordinal);
            left = 0;

            foreach (CopiedList mine in await _copy
                .ReadPendingAsync(scope, kind, cancellationToken)
                .ConfigureAwait(false))
            {
                try
                {
                    if (!await SendAsync(scope, mine, lists, awaited, cancellationToken).ConfigureAwait(false))
                    {
                        left++;
                    }
                }
                catch (ListRefusedException exception)
                {
                    // It stays here as it is, and must not hold up the others.
                    _logger.LogFailure(exception, "Sending a list");
                }
            }

            await _copy.ReceiveAsync(scope, kind, [.. lists.Values], cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Sends one list, merged with what the server has if that changed.
    /// </summary>
    /// <param name="scope">Whose list.</param>
    /// <param name="mine">The list.</param>
    /// <param name="lists">What the server has, brought up to date with what it took.</param>
    /// <param name="awaited">The list whose fate the caller tells about, if there is one.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>
    /// <see langword="false"/> when somebody saved the list since <paramref name="lists"/> was read.
    /// </returns>
    private async Task<bool> SendAsync(
        string scope,
        CopiedList mine,
        Dictionary<string, StoredList> lists,
        string? awaited,
        CancellationToken cancellationToken)
    {
        if (!lists.TryGetValue(mine.Id, out StoredList? theirs))
        {
            if (mine is { IsDeleted: false, ServerList: null })
            {
                await InsertAsync(scope, mine, cancellationToken).ConfigureAwait(false);
                lists[mine.Id] = new StoredList(mine.Id, mine.List, 1, mine.Sharing);

                return true;
            }

            await LoseAsync(scope, mine, awaited).ConfigureAwait(false);

            return true;
        }

        if (mine.IsDeleted)
        {
            await AskAsync(scope, _server.DeleteAsync(mine.Id, cancellationToken)).ConfigureAwait(false);
            await _copy.RemoveAsync(scope, mine.Id, CancellationToken.None).ConfigureAwait(false);
            lists.Remove(mine.Id);

            return true;
        }

        TaskList merged = mine.ServerList is { } origin && mine.ServerVersion == theirs.Version
            ? mine.List
            : ListMerge.Merge(mine.ServerList ?? new TaskList(string.Empty), mine.List, theirs.List);
        int version = theirs.Version;

        if (!merged.HasSameContentAs(theirs.List))
        {
            switch (await AskAsync(scope, _server.UpdateAsync(mine.Id, merged, version, cancellationToken))
                .ConfigureAwait(false))
            {
                case UpdateResult.Saved:
                    version++;
                    break;

                case UpdateResult.Gone:
                    await LoseAsync(scope, mine, awaited).ConfigureAwait(false);
                    lists.Remove(mine.Id);

                    return true;

                default:
                    return false;
            }
        }

        await SettleAsync(scope, mine, merged, version).ConfigureAwait(false);
        lists[mine.Id] = theirs with { List = merged, Version = version };

        return true;
    }

    private async Task InsertAsync(string scope, CopiedList mine, CancellationToken cancellationToken)
    {
        await AskAsync(scope, InsertAsync()).ConfigureAwait(false);
        await SettleAsync(scope, mine, mine.List, 1).ConfigureAwait(false);

        async Task<bool> InsertAsync()
        {
            await _server.InsertAsync(mine.Id, mine.Kind, mine.List, cancellationToken).ConfigureAwait(false);

            return true;
        }
    }

    /// <summary>
    /// Notes that the server has a list. Not cancelled: it has it, whatever becomes of who asked.
    /// </summary>
    private Task SettleAsync(string scope, CopiedList mine, TaskList sent, int version)
        => _copy.SettleAsync(scope, mine.Id, mine.List, sent, version, CancellationToken.None);

    /// <summary>
    /// Drops a list the server does not have any more, and says so when it had been changed here.
    /// </summary>
    private async Task LoseAsync(string scope, CopiedList mine, string? awaited)
    {
        await _copy.RemoveAsync(scope, mine.Id, CancellationToken.None).ConfigureAwait(false);

        if (!mine.IsDeleted && mine.Id != awaited)
        {
            _reporter.Report(CoreText.GoneElsewhere(mine.List.Name));
        }
    }

    /// <summary>
    /// Waits for an answer of the server, and notes when there is none.
    /// </summary>
    private async Task<T> AskAsync<T>(string scope, Task<T> answer)
    {
        try
        {
            return await answer.ConfigureAwait(false);
        }
        catch (ListStorageException exception) when (exception is not ListRefusedException)
        {
            if (_status.Failed(scope, exception))
            {
                _logger.LogFailure(exception, "Asking the remote database");
            }

            throw;
        }
    }

    private async Task<T> InConversationAsync<T>(
        string scope,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken)
    {
        await _conversation.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            lock (_gate)
            {
                // Its turn came after the connection changed, or while it is about to.
                if (_suspensions > 0 || scope != ServerCopy.ScopeOf(_settings.Current.RemoteDatabase))
                {
                    throw new OperationCanceledException();
                }

                _current = source;
            }

            try
            {
                return await work(source.Token).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    _current = null;
                }
            }
        }
        finally
        {
            _conversation.Release();
        }
    }

    private void Resume()
    {
        lock (_gate)
        {
            _suspensions--;
        }
    }

    /// <summary>
    /// The time during which the server is not talked to.
    /// </summary>
    private sealed class Suspension(ServerSync sync) : IDisposable
    {
        public void Dispose()
        {
            // With another password the same server may answer.
            sync._status.Reset();
            sync.Resume();
            sync._conversation.Release();
        }
    }
}
