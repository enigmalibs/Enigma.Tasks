using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Where an exception ends up that nothing caught.
/// </summary>
/// <remarks>
/// It is a mistake in the application, and the one thing that must not happen is that nobody ever hears of it.
/// The user is told once. A mistake in something that is drawn comes back many times a second, and there is
/// nothing new to say about the second one; the log has them all.
/// </remarks>
public sealed class LastResort : IDisposable
{
    private readonly IFailureReporter _reporter;
    private readonly ILogger<LastResort> _logger;
    private int _told;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="reporter">Tells the user.</param>
    /// <param name="logger">Keeps the exception.</param>
    public LastResort(IFailureReporter reporter, ILogger<LastResort> logger)
    {
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(logger);

        _reporter = reporter;
        _logger = logger;
    }

    /// <summary>
    /// Starts logging what ends the process, and what a task took with it. What the thread of the user interface
    /// throws is handed to <see cref="Handle"/> by the application, whose framework says how.
    /// </summary>
    public void Subscribe()
    {
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    /// <summary>
    /// Logs an exception the application survives, and tells the user the first time.
    /// </summary>
    /// <param name="exception">What nothing caught.</param>
    public void Handle(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException)
        {
            // How a command ends that was cancelled: somebody asked for it.
            return;
        }

        _logger.LogCritical(exception, "An exception was not handled");

        if (Interlocked.Exchange(ref _told, 1) == 0)
        {
            _reporter.Report(CoreText.UnexpectedFailure);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
    }

    /// <summary>
    /// Writes down what is about to end the process. There is nobody left to tell.
    /// </summary>
    internal void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        => _logger.LogCritical(e.ExceptionObject as Exception, "An exception ended the application");

    /// <summary>
    /// Writes down what a discarded task took with it, some time ago: too late to be of use to the user.
    /// </summary>
    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger.LogCritical(e.Exception, "The exception of a task was never observed");
        e.SetObserved();
    }
}
