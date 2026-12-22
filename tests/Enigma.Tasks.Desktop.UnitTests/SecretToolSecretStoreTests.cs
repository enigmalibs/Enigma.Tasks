using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Desktop.Services.Secrets;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What the keyring's command is asked, and what its answers mean. The command itself never runs.
/// </summary>
public sealed class SecretToolSecretStoreTests
{
    private const string Name = "remote-database-password";
    private const string Secret = "pä ss;\"'=";

    private readonly ScriptedCommandRunner _runner = new();

    [Fact]
    public async Task Writing_HandsTheSecretOverOnTheStandardInputOnly()
    {
        await Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken);

        (string fileName, var arguments, string? input) = Assert.Single(_runner.Ran);
        Assert.Equal("secret-tool", fileName);
        Assert.Equal(["store", "--label=Enigma.Tasks: " + Name, "service", "enigma-tasks", "secret", Name], arguments);
        Assert.Equal(Secret, input);
    }

    [Theory]
    [InlineData("pä ss")]
    [InlineData("pä ss\n")]
    public async Task Reading_ReturnsWhatTheKeyringHolds(string output)
    {
        Answer(0, output, "");

        Assert.Equal("pä ss", await Open().ReadAsync(Name, TestContext.Current.CancellationToken));

        (string fileName, var arguments, string? input) = Assert.Single(_runner.Ran);
        Assert.Equal("secret-tool", fileName);
        Assert.Equal(["lookup", "service", "enigma-tasks", "secret", Name], arguments);
        Assert.Null(input);
    }

    [Fact]
    public async Task Reading_ASecretThatIsNotThereIsNotAnError()
    {
        Answer(1, "", "");

        Assert.Null(await Open().ReadAsync(Name, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Deleting_ClearsIt()
    {
        await Open().DeleteAsync(Name, TestContext.Current.CancellationToken);

        Assert.Equal(["clear", "service", "enigma-tasks", "secret", Name], Assert.Single(_runner.Ran).Arguments);
    }

    [Fact]
    public async Task AnyOtherExit_CarriesTheFirstLineOfTheError()
    {
        Answer(1, "", "secret-tool: The name is not activatable\nmore\n");
        SecretToolSecretStore store = Open();

        await AssertFailsAsync("secret-tool: The name is not activatable", () => store.ReadAsync(Name));
        await AssertFailsAsync("secret-tool: The name is not activatable", () => store.WriteAsync(Name, Secret));
        await AssertFailsAsync("secret-tool: The name is not activatable", () => store.DeleteAsync(Name));

        Answer(2, "", "");
        await AssertFailsAsync("secret-tool failed with exit code 2.", () => store.ReadAsync(Name));
    }

    [Fact]
    public async Task AMissingCommand_SaysWhatToInstall()
    {
        _runner.Answer = _ => Task.FromException<CommandResult>(new Win32Exception(2));

        await AssertFailsAsync(
            "secret-tool is not installed (package libsecret, or libsecret-tools on Debian and Ubuntu).",
            () => Open().WriteAsync(Name, Secret));
    }

    [Fact]
    public async Task AKeyringThatNeverAnswers_IsGivenUpOn()
    {
        _runner.Answer = NeverAsync;
        SecretToolSecretStore store = new(_runner, TimeSpan.FromMilliseconds(20));

        await AssertFailsAsync("The keyring did not answer.", () => store.ReadAsync(Name));
    }

    [Fact]
    public async Task ACancelledCall_StaysACancellation()
    {
        _runner.Answer = NeverAsync;
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Open().ReadAsync(Name, cancelled.Token));
    }

    [Fact]
    public async Task ANameThatIsNotASimpleOne_NeverReachesTheCommand()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Open().ReadAsync("../x", TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(
            () => Open().WriteAsync("Not Simple", Secret, TestContext.Current.CancellationToken));

        Assert.Empty(_runner.Ran);
    }

    private static async Task AssertFailsAsync(string message, Func<Task> call)
        => Assert.Equal(message, (await Assert.ThrowsAsync<SecretStoreException>(call)).Message);

    private static async Task<CommandResult> NeverAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);

        return new CommandResult(0, "", "");
    }

    private void Answer(int exitCode, string output, string error)
        => _runner.Answer = _ => Task.FromResult(new CommandResult(exitCode, output, error));

    private SecretToolSecretStore Open() => new(_runner);
}
