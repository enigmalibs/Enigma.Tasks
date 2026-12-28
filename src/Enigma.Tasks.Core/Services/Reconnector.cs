using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Reads the lists again now and then while the server does not answer, so that the application comes back online by
/// itself.
/// </summary>
/// <remarks>
/// <para>
/// Only while waiting may help: a password that is refused is refused again, and some servers lock out whoever insists.
/// While the server answers, nothing runs.
/// </para>
/// <para>
/// It lives on the user interface's thread, which it is started on and which the lists belong to: hence the explicit
/// <c>ConfigureAwait(true)</c>.
/// </para>
/// </remarks>
public sealed class Reconnector : IDisposable
{
    /// <summary>
    /// How long to wait before asking again: short enough for somebody who walks out of a shop, long enough for the
    /// battery.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly ServerStatus _status;
    private readonly BackgroundTasks _background;
    private readonly TimeProvider _time;
    private readonly ILogger<Reconnector> _logger;
    private CancellationTokenSource? _running;

    /// <summary>
    /// Initialises a new instance, which does nothing until it is started.
    /// </summary>
    /// <param name="status">Says whether the server answers.</param>
    /// <param name="background">Watches what is not waited for.</param>
    /// <param name="time">The clock.</param>
    /// <param name="logger">Keeps what goes wrong while nobody looks.</param>
    public Reconnector(
        ServerStatus status,
        BackgroundTasks background,
        TimeProvider time,
        ILogger<Reconnector> logger)
    {
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);

        _status = status;
        _background = background;
        _time = time;
        _logger = logger;
    }

    /// <summary>
    /// Asks again from now on, whenever that makes sense. Does nothing when it already does.
    /// </summary>
    /// <param name="refresh">Reads the lists again. It says nothing when that fails: nobody asked.</param>
    public void Start(Func<CancellationToken, Task> refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);

        if (_running is null)
        {
            _running = new CancellationTokenSource();
            _background.WatchQuietly(RunAsync(refresh, _running.Token));
        }
    }

    /// <summary>
    /// Stops asking, for an application nobody looks at.
    /// </summary>
    public void Stop()
    {
        _running?.Cancel();
        _running?.Dispose();
        _running = null;
    }

    /// <inheritdoc />
    public void Dispose() => Stop();

    private async Task RunAsync(Func<CancellationToken, Task> refresh, CancellationToken cancellationToken)
    {
        while (true)
        {
            await WaitForFailureAsync(cancellationToken).ConfigureAwait(true);
            await Task.Delay(Interval, _time, cancellationToken).ConfigureAwait(true);

            if (!_status.MayEnd)
            {
                continue;
            }

            try
            {
                await refresh(cancellationToken).ConfigureAwait(true);
            }
            catch (ServerUnavailableException)
            {
                // Still nothing. It is on screen, and was logged when it began.
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Whatever it is, the next attempt may do better.
                _logger.LogFailure(exception, "Asking the remote database again");
            }
        }
    }

    /// <summary>
    /// Waits until the server does not answer, for a reason that may end by itself.
    /// </summary>
    private async Task WaitForFailureAsync(CancellationToken cancellationToken)
    {
        TaskCompletionSource failed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _status.Changed += Look;

        try
        {
            Look(this, EventArgs.Empty);
            await failed.Task.WaitAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _status.Changed -= Look;
        }

        void Look(object? sender, EventArgs e)
        {
            if (_status.MayEnd)
            {
                failed.TrySetResult();
            }
        }
    }
}
