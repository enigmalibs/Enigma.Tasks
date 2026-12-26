using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Diagnostics;

/// <summary>
/// Writes the log to a text file that never takes more room than it was given.
/// </summary>
/// <remarks>
/// <para>
/// Once the file is full it becomes the older one, which it replaces, and a new one is started: the last
/// failures are always there, in at most two files. The file is opened for each entry. An application that logs
/// its failures writes a few lines on a bad day, and a file nobody keeps open can be read, moved or deleted while
/// the application runs.
/// </para>
/// <para>
/// A log that cannot be written is given up in silence: it is there to explain a failure, and must never be one.
/// </para>
/// </remarks>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private const int DefaultSize = 1024 * 1024;

    private readonly string _path;
    private readonly int _size;
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();

    /// <summary>
    /// Initialises a new instance. Nothing is created before there is something to write.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="size">The most bytes one file holds; 1 MB by default.</param>
    /// <param name="time">Says what time it is; the system's clock by default.</param>
    public FileLoggerProvider(string path, int size = DefaultSize, TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        _path = path;
        _size = size;
        _time = time ?? TimeProvider.System;
        OlderPath = Path.ChangeExtension(path, ".old" + Path.GetExtension(path));
    }

    /// <summary>
    /// Gets the file that holds what was written before the current one was started.
    /// </summary>
    public string OlderPath { get; }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    /// <inheritdoc />
    /// <remarks>No file is open between two entries.</remarks>
    public void Dispose()
    {
    }

    private void Write(string category, LogLevel level, string message, Exception? exception)
    {
        StringBuilder text = new();
        text.Append(CultureInfo.InvariantCulture, $"{_time.GetLocalNow():yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {category}: {message}")
            .AppendLine();

        if (exception is not null)
        {
            text.AppendLine(exception.ToString());
        }

        byte[] entry = Encoding.UTF8.GetBytes(text.ToString());

        lock (_gate)
        {
            try
            {
                Append(entry.AsSpan(0, Math.Min(entry.Length, _size)));
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // See the remarks of the class.
            }
        }
    }

    private void Append(ReadOnlySpan<byte> entry)
    {
        if (Path.GetDirectoryName(_path) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
        }

        FileInfo file = new(_path);

        if (file.Exists && file.Length + entry.Length > _size)
        {
            file.MoveTo(OlderPath, overwrite: true);
        }

        FileStreamOptions options = new()
        {
            Mode = FileMode.Append,
            Access = FileAccess.Write,
            Share = FileShare.ReadWrite | FileShare.Delete,
        };

        if (!OperatingSystem.IsWindows())
        {
            // An error can name a server or a file: that is nobody else's business on a shared computer.
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        using FileStream stream = new(_path, options);
        stream.Write(entry);
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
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
            if (IsEnabled(logLevel))
            {
                provider.Write(category, logLevel, formatter(state, exception), exception);
            }
        }
    }
}
