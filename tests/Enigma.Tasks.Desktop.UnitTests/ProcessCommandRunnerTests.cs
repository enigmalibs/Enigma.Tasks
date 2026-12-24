using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Desktop.Services.Secrets;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The runner over real processes, with the shell every Unix has — never the keyring's command.
/// </summary>
public sealed class ProcessCommandRunnerTests
{
    private readonly ProcessCommandRunner _runner = new();

    [Fact]
    public async Task ACommand_GetsItsInputAndItsAnswerIsWhole()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Needs a Unix shell.");

        CommandResult result = await _runner.RunAsync(
            "sh",
            ["-c", "cat; echo oops >&2; exit 3"],
            "pä ss;\"'=",
            TestContext.Current.CancellationToken);

        Assert.Equal(new CommandResult(3, "pä ss;\"'=", "oops\n"), result);
    }

    [Fact]
    public async Task ACommandThatDoesNotReadItsInput_IsNotAnError()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Needs a Unix shell.");

        CommandResult result = await _runner.RunAsync(
            "sh",
            ["-c", "exit 1"],
            new string('x', 1_000_000),
            TestContext.Current.CancellationToken);

        Assert.Equal(1, result.ExitCode);
    }

    [Fact]
    public async Task ACancelledCommand_IsEnded()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Needs a Unix shell.");
        using CancellationTokenSource limit = new(TimeSpan.FromMilliseconds(100));
        long started = Stopwatch.GetTimestamp();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _runner.RunAsync("sh", ["-c", "sleep 30"], null, limit.Token));

        Assert.True(Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task AMissingCommand_IsAWin32Exception()
        => await Assert.ThrowsAsync<Win32Exception>(
            () => _runner.RunAsync("enigma-no-such-command", [], null, TestContext.Current.CancellationToken));

    /// <summary>
    /// .NET itself would start it: a folder somebody else filled must not choose what gets the password.
    /// </summary>
    [Fact]
    public async Task AProgramInTheWorkingDirectory_IsNotStarted()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Needs a Unix shell.");
        string name = "enigma-planted-" + Guid.NewGuid().ToString("N");
        string planted = Plant(Directory.GetCurrentDirectory(), name);

        try
        {
            await Assert.ThrowsAsync<Win32Exception>(
                () => _runner.RunAsync(name, [], null, TestContext.Current.CancellationToken));
        }
        finally
        {
            File.Delete(planted);
        }
    }

    [Fact]
    public void FindingAProgram_TakesTheFirstAbsoluteFolderThatHasIt()
    {
        InTempFolders((first, second) =>
        {
            Plant(second, "tool");
            Assert.Equal(Path.Combine(second, "tool"), Find("tool", first, second));

            Plant(first, "tool");
            Assert.Equal(Path.Combine(first, "tool"), Find("tool", first, second));
        });
    }

    [Fact]
    public void FindingAProgram_SkipsAFileThatCannotRunAndAFolder()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no executable bit.");

        InTempFolders((first, second) =>
        {
            string text = Plant(first, "tool", executable: false);
            File.CreateSymbolicLink(Path.Combine(first, "link"), text);
            Directory.CreateDirectory(Path.Combine(first, "folder"));
            Assert.Null(Find("tool", first, second));
            Assert.Null(Find("link", first, second));
            Assert.Null(Find("folder", first, second));

            Plant(second, "tool");
            Assert.Equal(Path.Combine(second, "tool"), Find("tool", first, second));
        });
    }

    /// <summary>
    /// The folder is there, and holds the program: only the way it is written differs.
    /// </summary>
    [Fact]
    public void FindingAProgram_SkipsEmptyAndRelativeFolders()
    {
        string working = Directory.GetCurrentDirectory();
        string name = "enigma-planted-" + Guid.NewGuid().ToString("N");
        string planted = Plant(working, name);

        try
        {
            string relative = Path.Combine("..", Path.GetFileName(working));

            Assert.Null(Find(name, "", ".", relative));
            Assert.Null(ProcessCommandRunner.FindProgram(name, ""));
            Assert.Null(ProcessCommandRunner.FindProgram(name, null));
            Assert.Equal(planted, Find(name, "", ".", relative, working));
        }
        finally
        {
            File.Delete(planted);
        }
    }

    private static string? Find(string name, params string[] folders)
        => ProcessCommandRunner.FindProgram(name, string.Join(Path.PathSeparator, folders));

    private static void InTempFolders(Action<string, string> body)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("enigma-tasks-tests-");

        try
        {
            body(root.CreateSubdirectory("first").FullName, root.CreateSubdirectory("second").FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static string Plant(string folder, string name, bool executable = true)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllText(path, "#!/bin/sh\nexit 0\n");

        if (executable && !OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, File.GetUnixFileMode(path) | UnixFileMode.UserExecute);
        }

        return path;
    }
}
