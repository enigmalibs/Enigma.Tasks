using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Looks after the tasks nobody waits for, such as what a property setter starts.
/// </summary>
/// <remarks>
/// A task that is only discarded takes its exception with it: the user believes that what they asked for was
/// done, and nothing says otherwise. A cancelled one says nothing here either, because somebody asked for that.
/// </remarks>
public sealed class BackgroundTasks
{
    private readonly IFailureReporter _reporter;
    private readonly ILogger<BackgroundTasks> _logger;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="reporter">Tells the user.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public BackgroundTasks(IFailureReporter reporter, ILogger<BackgroundTasks> logger)
    {
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(logger);

        _reporter = reporter;
        _logger = logger;
    }

    /// <summary>
    /// Logs the failure of a task, and tells the user.
    /// </summary>
    /// <param name="task">The task, already started.</param>
    public void Watch(Task task)
    {
        ArgumentNullException.ThrowIfNull(task);

        _ = WatchAsync(task, _reporter);
    }

    /// <summary>
    /// Logs the failure of a task and says nothing: for what is not worth interrupting anybody over, such as a
    /// folded card that will be open the next time.
    /// </summary>
    /// <param name="task">The task, already started.</param>
    public void WatchQuietly(Task task)
    {
        ArgumentNullException.ThrowIfNull(task);

        _ = WatchAsync(task, reporter: null);
    }

    private async Task WatchAsync(Task task, IFailureReporter? reporter)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Asked for.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A background task failed");

            // What a disk or a server refuses explains itself. The text of anything else is for a developer.
            reporter?.Report(exception is IOException or UnauthorizedAccessException
                ? exception.Message
                : CoreText.UnexpectedFailure);
        }
    }
}
