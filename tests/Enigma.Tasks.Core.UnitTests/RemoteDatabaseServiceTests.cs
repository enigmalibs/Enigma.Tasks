using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Npgsql;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The saved connection, its password, and when that password may be used.
/// </summary>
public sealed class RemoteDatabaseServiceTests : IDisposable
{
    private const string Password = "hunter2;=";
    private const string EnterPassword = "Enter the password for this server.";

    private static readonly RemoteDatabaseSettings _server = new()
    {
        Host = "db.example.org",
        Database = "tasks",
        Username = "alex",
    };

    private readonly TempWorkspace _workspace = new();
    private readonly RecordingSecretStore _secrets = new();
    private readonly ScriptedConnectionTester _tester = new();

    /// <inheritdoc />
    public void Dispose() => _workspace.Dispose();

    [Fact]
    public async Task ASavedConnection_IsWholeAgainAfterARestart()
    {
        RemoteSaveResult result = await Open().SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        Assert.Equal(new RemoteSaveResult(true, true, null), result);
        Assert.Equal(Password, PasswordIn(await Open().GetConnectionStringAsync(TestContext.Current.CancellationToken)));

        string file = await File.ReadAllTextAsync(_workspace.Settings.SettingsPath, TestContext.Current.CancellationToken);
        Assert.Contains("\"passwordSaved\": true", file, StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", file, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnEmptyPassword_KeepsTheOneOfTheSameServer()
    {
        await Open().SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        RemoteSaveResult result = await Open().SaveAsync(
            _server with { Host = "DB.example.org", Database = "other" },
            "",
            TestContext.Current.CancellationToken);

        Assert.True(result is { Saved: true, PasswordRemembered: true });
        Assert.Equal("other", _workspace.Settings.Current.RemoteDatabase?.Database);
        Assert.Equal(Password, _secrets.Secrets[RemoteDatabaseService.PasswordSecretName]);
    }

    [Theory]
    [InlineData("evil.example.org", 5432, "alex")]
    [InlineData("db.example.org", 5433, "alex")]
    [InlineData("db.example.org", 5432, "Alex")]
    public async Task AnEmptyPassword_IsRefusedForAnotherServer(string host, int port, string username)
    {
        RemoteDatabaseService service = Open();
        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        RemoteDatabaseSettings other = _server with { Host = host, Port = port, Username = username };

        Assert.Equal(
            new RemoteSaveResult(false, false, EnterPassword),
            await service.SaveAsync(other, "", TestContext.Current.CancellationToken));
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.PasswordRequired, EnterPassword),
            await service.TestAsync(other, null, TestContext.Current.CancellationToken));

        Assert.Equal(_server with { PasswordSaved = true }, service.Current);
        Assert.Empty(_tester.Tried);
    }

    [Fact]
    public async Task AStoreThatFails_StillSavesAndKeepsThePasswordForThisRun()
    {
        _secrets.Failure = new SecretStoreException("The keyring is locked.");
        RemoteDatabaseService service = Open();

        RemoteSaveResult result = await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        Assert.Equal(
            new RemoteSaveResult(
                true,
                false,
                "The password could not be kept: The keyring is locked. It will be asked again after a restart."),
            result);
        await AssertKnownForThisRunOnlyAsync(service);
    }

    [Fact]
    public async Task AStoreThatForgets_StillSavesAndKeepsThePasswordForThisRun()
    {
        _secrets.IsPersistent = false;
        RemoteDatabaseService service = Open();

        RemoteSaveResult result = await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        Assert.False(service.RemembersPasswords);
        Assert.Equal(
            new RemoteSaveResult(
                true,
                false,
                "This system has nowhere safe to keep the password. It will be asked again after a restart."),
            result);
        Assert.Empty(_secrets.Secrets);
        await AssertKnownForThisRunOnlyAsync(service);
    }

    [Fact]
    public async Task ASavedPasswordThatIsGone_IsAskedForAgain()
    {
        await Open().SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        _secrets.Secrets.Clear();

        RemoteConnectionResult result = await Open().TestAsync(_server, "", TestContext.Current.CancellationToken);

        Assert.Equal(
            new RemoteConnectionResult(
                RemoteConnectionFailure.PasswordRequired,
                "The saved password could not be read back. Enter it again."),
            result);

        _secrets.Failure = new SecretStoreException("locked");
        Assert.Equal(result, await Open().TestAsync(_server, "", TestContext.Current.CancellationToken));
        Assert.Null(await Open().GetConnectionStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ATest_UsesWhatWasTypedAndSavesNothing()
    {
        _tester.Result = new RemoteConnectionResult(RemoteConnectionFailure.TimedOut, "slow");

        Assert.Same(_tester.Result, await Open().TestAsync(_server, Password, TestContext.Current.CancellationToken));

        Assert.Equal(Password, PasswordIn(Assert.Single(_tester.Tried)));
        Assert.Null(_workspace.Settings.Current.RemoteDatabase);
        Assert.Empty(_secrets.Secrets);
    }

    [Fact]
    public async Task IncompleteSettings_AreNeitherSavedNorTested()
    {
        RemoteDatabaseSettings incomplete = _server with { Database = "" };

        Assert.Equal(
            new RemoteSaveResult(false, false, "Enter the database name."),
            await Open().SaveAsync(incomplete, Password, TestContext.Current.CancellationToken));
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.InvalidSettings, "Enter the database name."),
            await Open().TestAsync(incomplete, Password, TestContext.Current.CancellationToken));
        Assert.Empty(_secrets.Secrets);
        Assert.Empty(_tester.Tried);
    }

    [Fact]
    public async Task Removing_ForgetsTheConnectionAndItsPassword()
    {
        RemoteDatabaseService service = Open();
        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        await service.RemoveAsync(TestContext.Current.CancellationToken);

        Assert.Null(service.Current);
        Assert.Empty(_secrets.Secrets);
        Assert.Null(await service.GetConnectionStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Removing_ForgetsTheConnectionEvenWhenThePasswordCannotBeDeleted()
    {
        RemoteDatabaseService service = Open();
        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        _secrets.Failure = new SecretStoreException("locked");

        await Assert.ThrowsAsync<SecretStoreException>(() => service.RemoveAsync(TestContext.Current.CancellationToken));

        Assert.Null(service.Current);
    }

    private static string? PasswordIn(string? connectionString)
        => new NpgsqlConnectionStringBuilder(connectionString).Password;

    private async Task AssertKnownForThisRunOnlyAsync(RemoteDatabaseService service)
    {
        Assert.False(service.Current?.PasswordSaved);
        Assert.True((await service.TestAsync(_server, "", TestContext.Current.CancellationToken)).Succeeded);
        Assert.Equal(Password, PasswordIn(Assert.Single(_tester.Tried)));
        Assert.NotNull(await service.GetConnectionStringAsync(TestContext.Current.CancellationToken));
        Assert.Null(await Open().GetConnectionStringAsync(TestContext.Current.CancellationToken));
    }

    private RemoteDatabaseService Open() => new(_workspace.Settings, _secrets, _tester);
}
