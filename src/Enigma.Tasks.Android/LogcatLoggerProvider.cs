using System;
using Android.Util;
using Microsoft.Extensions.Logging;
using AndroidLog = Android.Util.Log;

namespace Enigma.Tasks.Android;

/// <summary>
/// Writes the log to the phone's own, which Android keeps, shares between applications and empties by itself.
/// </summary>
/// <remarks>
/// Read it with <c>adb logcat -s Enigma.Tasks</c>.
/// </remarks>
public sealed class LogcatLoggerProvider : ILoggerProvider
{
    private const string Tag = "Enigma.Tasks";

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new LogcatLogger(categoryName);

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private sealed class LogcatLogger(string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string text = category + ": " + formatter(state, exception);

            _ = AndroidLog.WriteLine(PriorityOf(logLevel), Tag, exception is null ? text : text + Environment.NewLine + exception);
        }

        private static LogPriority PriorityOf(LogLevel level) => level switch
        {
            LogLevel.Trace => LogPriority.Verbose,
            LogLevel.Debug => LogPriority.Debug,
            LogLevel.Information => LogPriority.Info,
            LogLevel.Warning => LogPriority.Warn,
            LogLevel.Critical => LogPriority.Assert,
            _ => LogPriority.Error,
        };
    }
}
