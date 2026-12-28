using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// A log that is kept in memory, for a test that wants to know what was written to it.
/// </summary>
public sealed class RecordingLog : ILoggerProvider, ILoggerFactory
{
    private readonly Lock _gate = new();
    private readonly List<LogEntry> _entries = [];
    private TaskCompletionSource _next = NextEntry();

    /// <summary>
    /// Gets what was written so far, in order.
    /// </summary>
    public IReadOnlyList<LogEntry> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>
    /// Waits for something to be written.
    /// </summary>
    /// <param name="count">How many entries there are by then, the ones written before included.</param>
    /// <param name="cancellationToken">Ends the wait with the test.</param>
    /// <returns>The last of them.</returns>
    public async Task<LogEntry> WaitForAsync(int count, CancellationToken cancellationToken)
    {
        while (true)
        {
            Task next;

            lock (_gate)
            {
                if (_entries.Count >= count)
                {
                    return _entries[count - 1];
                }

                next = _next.Task;
            }

            await next.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    /// <inheritdoc />
    /// <remarks>There is no other provider: everything is kept here.</remarks>
    public void AddProvider(ILoggerProvider provider)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private void Add(LogEntry entry)
    {
        lock (_gate)
        {
            _entries.Add(entry);
            _next.SetResult();
            _next = NextEntry();
        }
    }

    private static TaskCompletionSource NextEntry() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class Logger(RecordingLog log, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => log.Add(new LogEntry(category, logLevel, formatter(state, exception), exception));
    }
}

/// <summary>
/// One line of a <see cref="RecordingLog"/>.
/// </summary>
/// <param name="Category">Who wrote it.</param>
/// <param name="Level">How serious it is.</param>
/// <param name="Message">What it says.</param>
/// <param name="Exception">What was caught, if anything.</param>
public sealed record LogEntry(string Category, LogLevel Level, string Message, Exception? Exception);
