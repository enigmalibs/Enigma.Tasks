using System;
using System.ComponentModel;
using System.Diagnostics;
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
}
