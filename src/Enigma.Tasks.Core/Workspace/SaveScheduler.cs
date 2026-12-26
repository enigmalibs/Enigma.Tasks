using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// Writes a list out shortly after it stops changing.
/// </summary>
/// <remarks>
/// <para>
/// Ticking a box is a save, and so is every keystroke in a rename box. Writing on each of them
/// would put the disk in the middle of the interaction; not writing until the user asks would
/// reintroduce the one thing a checklist must never have — a way to lose what you just ticked.
/// The middle is this: a change schedules a write, a further change within the delay replaces
/// the pending one, and closing the application flushes whatever is still waiting.
/// </para>
/// <para>
/// Pending writes are keyed by list, so several can be waiting at once without stepping on each
/// other. They are written one after the other, from a copy taken when their turn is decided: the
/// list itself belongs to the interface, which goes on changing it.
/// </para>
/// </remarks>
public sealed class SaveScheduler : IAsyncDisposable, IDisposable
{
    /// <summary>
    /// How long a list waits for its changes to stop, unless told otherwise.
    /// </summary>
    public static readonly TimeSpan DefaultDelay = TimeSpan.FromMilliseconds(400);

    private readonly IListWriter _writer;
    private readonly TimeSpan _delay;
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Pending> _pending = new(StringComparer.Ordinal);
    private Task _writes = Task.CompletedTask;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="writer">Where the lists are written.</param>
    /// <param name="delay">
    /// How long to wait for the changes to stop. The default coalesces a burst of typing without
    /// being long enough to lose anything that matters.
    /// </param>
    /// <param name="time">The clock the wait goes by, the system's unless told otherwise.</param>
    public SaveScheduler(IListWriter writer, TimeSpan? delay = null, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(writer);

        _writer = writer;
        _delay = delay ?? DefaultDelay;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// Raised when a scheduled write failed.
    /// </summary>
    /// <remarks>
    /// <strong>Raised on the thread the write ran on</strong>, which is never the one that
    /// scheduled it: the whole point of the scheduler is that the write happens later. A
    /// subscriber that touches a user interface must marshal onto its own thread first.
    /// </remarks>
    public event EventHandler<WorkspaceSaveFailedEventArgs>? SaveFailed;

    /// <summary>
    /// Gets a value indicating whether a write is waiting to happen.
    /// </summary>
    public bool HasPending
    {
        get
        {
            lock (_gate)
            {
                return _pending.Count > 0;
            }
        }
    }

    /// <summary>
    /// Finds what would cut short the wait of a list, for the tests to see that it is released.
    /// </summary>
    /// <param name="id">The list.</param>
    /// <returns>Its source, or <see langword="null"/> when nothing waits.</returns>
    internal CancellationTokenSource? DelayOf(string id)
    {
        lock (_gate)
        {
            return _pending.GetValueOrDefault(id)?.Cancellation;
        }
    }

    /// <summary>
    /// Notes that a list changed and should be written shortly.
    /// </summary>
    /// <param name="entry">The list that changed.</param>
    public void Schedule(WorkspaceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        Pending pending;

        lock (_gate)
        {
            if (_pending.TryGetValue(entry.Id, out Pending? existing))
            {
                existing.Cancellation.Cancel();
            }

            pending = new Pending(entry);
            _pending[entry.Id] = pending;
        }

        _ = WaitThenWriteAsync(pending);
    }

    /// <summary>
    /// Writes everything that is still waiting, right now.
    /// </summary>
    /// <param name="cancellationToken">Cancels the writes.</param>
    /// <returns>A task that completes once every pending list is on disk.</returns>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        Task writes;

        lock (_gate)
        {
            foreach (Pending pending in _pending.Values)
            {
                pending.Cancellation.Cancel();
                Enqueue(pending.Entry, cancellationToken);
            }

            _pending.Clear();

            // Including a write that had already started: closing the application right after it began
            // must not cut it short.
            writes = _writes;
        }

        await writes.ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await FlushAsync().ConfigureAwait(false);
        Discard();
    }

    /// <summary>
    /// Drops whatever is still waiting, without writing it.
    /// </summary>
    /// <remarks>
    /// The container disposes its singletons synchronously, and a <c>Dispose</c> that blocked on
    /// a write would be a deadlock waiting to happen on the way out. Durability is not left to
    /// chance for it: the application flushes explicitly before the host is disposed, and
    /// <see cref="DisposeAsync"/> flushes for anyone who can await. This is the last-resort
    /// cleanup of the timers themselves.
    /// </remarks>
    public void Dispose() => Discard();

    private void Discard()
    {
        lock (_gate)
        {
            foreach (Pending pending in _pending.Values)
            {
                pending.Cancellation.Cancel();
            }

            _pending.Clear();
        }
    }

    /// <summary>
    /// Waits for the changes to stop, then writes the list unless something else took care of it. Owns the source of
    /// the wait, which the others only cancel.
    /// </summary>
    private async Task WaitThenWriteAsync(Pending pending)
    {
        try
        {
            // Back on the thread that scheduled it, when it has a context: the one that changes the
            // list, and so the one that can copy it.
            await Task.Delay(_delay, _time, pending.Cancellation.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // Replaced by a later change, or flushed already.
        }

        lock (_gate)
        {
            try
            {
                if (_pending.TryGetValue(pending.Entry.Id, out Pending? current) && current == pending)
                {
                    _pending.Remove(pending.Entry.Id);
                    Enqueue(pending.Entry, CancellationToken.None);
                }
            }
            finally
            {
                // Here and nowhere else, whatever ended the wait. The others cancel it while they hold the gate, and
                // forget it before they let go: none can be left with a source that is gone.
                pending.Cancellation.Dispose();
            }
        }
    }

    /// <summary>
    /// Copies a list and writes the copy once the writes before it are done. The caller holds the gate.
    /// </summary>
    /// <param name="entry">The list.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    private void Enqueue(WorkspaceEntry entry, CancellationToken cancellationToken)
        => _writes = WriteAsync(_writes, entry.Snapshot(), cancellationToken);

    private async Task WriteAsync(Task previous, WorkspaceEntry entry, CancellationToken cancellationToken)
    {
        // A cancelled flush says nothing about this write.
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        try
        {
            await _writer.SaveAsync(entry, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Not only what is expected: whatever stopped the write, the list is not saved, and the writes that
            // come after this one must still run.
            SaveFailed?.Invoke(this, new WorkspaceSaveFailedEventArgs(entry, exception));
        }
    }

    private sealed class Pending
    {
        public Pending(WorkspaceEntry entry) => Entry = entry;

        public WorkspaceEntry Entry { get; }

        public CancellationTokenSource Cancellation { get; } = new();
    }
}
