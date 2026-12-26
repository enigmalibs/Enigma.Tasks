using System;
using System.IO;
using System.Linq;
using Enigma.Tasks.Core.Diagnostics;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The log file: what a line says, how much room it takes, and that it is never in the way.
/// </summary>
public sealed class FileLoggerProviderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("enigma-tasks-log-tests").FullName;

    private string LogPath => Path.Combine(_folder, "logs", "enigma-tasks.log");

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void AFailure_IsWrittenWithItsTimeAndItsStack()
    {
        using FileLoggerProvider provider = new(LogPath, time: new Clock());
        ILogger logger = provider.CreateLogger("Lists");
        Assert.False(Directory.Exists(Path.GetDirectoryName(LogPath)));

        logger.LogError(Thrown("The disk is full."), "{Operation} failed", "Saving a list");
        logger.LogInformation("A second line");

        string[] lines = File.ReadAllLines(LogPath);
        Assert.Equal("2026-12-26 14:03:22.120 +00:00 [Error] Lists: Saving a list failed", lines[0]);
        Assert.Equal("System.IO.IOException: The disk is full.", lines[1]);
        Assert.Contains(nameof(Thrown), lines[2], StringComparison.Ordinal);
        Assert.Equal("2026-12-26 14:03:22.120 +00:00 [Information] Lists: A second line", lines[^1]);
    }

    [Fact]
    public void AFullFile_BecomesTheOlderOne_AndNeitherGrowsBeyondItsSize()
    {
        const int Size = 1000;
        using FileLoggerProvider provider = new(LogPath, Size);
        ILogger logger = provider.CreateLogger("Lists");

        foreach (int number in Enumerable.Range(1, 200))
        {
            logger.LogError("Failure {Number}", number);
            Assert.True(new FileInfo(LogPath).Length <= Size);
        }

        Assert.InRange(new FileInfo(provider.OlderPath).Length, 1, Size);
        Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(LogPath)!).Length);
        Assert.EndsWith("Failure 200", File.ReadLines(LogPath).Last(), StringComparison.Ordinal);

        // Nothing is lost between the two files.
        string[] kept = [.. File.ReadLines(provider.OlderPath), .. File.ReadLines(LogPath)];
        Assert.Equal(
            Enumerable.Range(201 - kept.Length, kept.Length),
            kept.Select(line => int.Parse(line.Split(' ')[^1], System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void AnEntryBiggerThanTheFile_IsCut()
    {
        using FileLoggerProvider provider = new(LogPath, 100);

        provider.CreateLogger("Lists").LogError("{Text}", new string('x', 500));

        Assert.Equal(100, new FileInfo(LogPath).Length);
    }

    /// <summary>
    /// A file stands where the folder should be: nothing can be written, whoever runs the test.
    /// </summary>
    [Fact]
    public void AFolderThatCannotBeWritten_StopsNothing()
    {
        File.WriteAllText(Path.Combine(_folder, "logs"), "");
        using FileLoggerProvider provider = new(LogPath);

        provider.CreateLogger("Lists").LogError("Lost");

        Assert.False(File.Exists(LogPath));
    }

    [Fact]
    public void TheFile_IsNobodyElsesToRead()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no file mode; the profile's folder is private.");
        using FileLoggerProvider provider = new(LogPath);

        provider.CreateLogger("Lists").LogError("Private");

        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(LogPath));
        }
    }

    private static IOException Thrown(string message)
    {
        try
        {
            throw new IOException(message);
        }
        catch (IOException exception)
        {
            return exception;
        }
    }

    private sealed class Clock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 26, 14, 3, 22, 120, TimeSpan.Zero);
    }
}
