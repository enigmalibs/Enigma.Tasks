using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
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
    private readonly RecordingLog _log = new();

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
    public async Task TheName_IsSavedWithTheConnection_Trimmed()
    {
        await Open().SaveAsync(_server with { ProfileName = "  Anna " }, Password, TestContext.Current.CancellationToken);

        Assert.Equal("Anna", Open().Current?.ProfileName);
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
        Assert.Equal(Password, PasswordIn(await Open().GetConnectionStringAsync(TestContext.Current.CancellationToken)));
    }

    [Theory]
    [InlineData("evil.example.org", 5432, "alex", null)]
    [InlineData("db.example.org", 5433, "alex", null)]
    [InlineData("db.example.org", 5432, "Alex", null)]
    [InlineData("db.example.org", 5432, "alex", "SSL Mode=VerifyCA")]
    [InlineData("db.example.org", 5432, "alex", "SSL Mode=Disable")]
    public async Task AnEmptyPassword_IsRefusedForAnotherServerOrWeakerProtection(
        string host,
        int port,
        string username,
        string? parameters)
    {
        RemoteDatabaseService service = Open();
        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        RemoteDatabaseSettings other = _server with
        {
            Host = host,
            Port = port,
            Username = username,
            Parameters = parameters,
        };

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

    [Theory]
    [InlineData("\"host\": \"db.example.org\"", "\"host\": \"evil.example.org\"")]
    [InlineData("\"port\": 5432", "\"port\": 5433")]
    [InlineData("\"username\": \"alex\"", "\"username\": \"bob\"")]
    [InlineData("\"parameters\": \"SSL Mode=Require\"", "\"parameters\": \"SSL Mode=Prefer\"")]
    [InlineData("\"parameters\": \"SSL Mode=Require\"", "\"parameters\": \"SSL Mode=\"")]
    public async Task ASettingsFileEditedByHand_DoesNotGetThePassword(string written, string edited)
    {
        RemoteDatabaseSettings server = _server with { Parameters = "SSL Mode=Require" };
        await Open().SaveAsync(server, Password, TestContext.Current.CancellationToken);
        RemoteDatabaseService service = Open(await EditSettingsAsync(written, edited));

        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.PasswordRequired, EnterPassword),
            await service.TestAsync(service.Current!, "", TestContext.Current.CancellationToken));
        Assert.Null(await service.GetConnectionStringAsync(TestContext.Current.CancellationToken));
        Assert.Empty(_tester.Tried);
    }

    [Fact]
    public async Task AnUntouchedSettingsFile_NeedsNoPasswordAfterARestart()
    {
        await Open().SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        RemoteDatabaseService service = Open(await ReopenSettingsAsync());

        Assert.True((await service.TestAsync(service.Current!, "", TestContext.Current.CancellationToken)).Succeeded);
        Assert.Equal(Password, PasswordIn(Assert.Single(_tester.Tried)));
    }

    [Fact]
    public async Task APasswordWhoseSettingsCouldNotBeWritten_IsNotUsedForTheOldServer()
    {
        await Open().SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        // A folder where the settings service writes its temporary file.
        string obstacle = _workspace.Settings.SettingsPath + ".tmp";
        Directory.CreateDirectory(obstacle);
        await Assert.ThrowsAnyAsync<Exception>(() => Open().SaveAsync(
            _server with { Host = "other.example.org" },
            "the other password",
            TestContext.Current.CancellationToken));
        Directory.Delete(obstacle);

        RemoteDatabaseService service = Open(await ReopenSettingsAsync());
        Assert.Equal("db.example.org", service.Current?.Host);
        Assert.Contains("the other password", Assert.Single(_secrets.Secrets).Value, StringComparison.Ordinal);
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.PasswordRequired, EnterPassword),
            await service.TestAsync(_server, "", TestContext.Current.CancellationToken));
        Assert.Empty(_tester.Tried);
    }

    [Fact]
    public async Task AStricterConnection_CannotGoBackWithoutThePassword()
    {
        RemoteDatabaseSettings weak = _server with { Parameters = "SSL Mode=Disable" };
        await Open().SaveAsync(weak, Password, TestContext.Current.CancellationToken);

        RemoteSaveResult result = await Open().SaveAsync(_server, "", TestContext.Current.CancellationToken);

        Assert.Equal(new RemoteSaveResult(true, true, null), result);
        Assert.Equal(Password, PasswordIn(await Open().GetConnectionStringAsync(TestContext.Current.CancellationToken)));
        Assert.Equal(
            RemoteConnectionFailure.PasswordRequired,
            (await Open().TestAsync(weak, "", TestContext.Current.CancellationToken)).Failure);
    }

    [Theory]
    [InlineData("hunter2")]
    [InlineData("12345")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"host\":null,\"port\":5432,\"username\":\"alex\",\"sslMode\":\"Disable\",\"password\":\"x\"}")]
    [InlineData("{\"host\":\"db.example.org\",\"port\":5432,\"username\":\"alex\",\"password\":\"x\"}")]
    public async Task ASecretThatDoesNotSayItsServer_IsAskedForAgain(string secret)
    {
        await Open().SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        _secrets.Secrets[RemoteDatabaseService.PasswordSecretName] = secret;

        Assert.Equal(
            new RemoteConnectionResult(
                RemoteConnectionFailure.PasswordRequired,
                "The saved password could not be read back. Enter it again."),
            await Open().TestAsync(_server, "", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void ABoundPassword_IsOneLineAndDoesNotPrintItself()
    {
        ServerPassword bound = ServerPassword.For(_server, "hunter2\n\"é");

        Assert.Equal("alex@db.example.org:5432", bound.ToString());
        Assert.DoesNotContain('\n', bound.Serialize());
        Assert.Equal(bound, ServerPassword.Parse(bound.Serialize()));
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
            new RemoteSaveResult(false, false, "The connection string needs the database's name: Database=…"),
            await Open().SaveAsync(incomplete, Password, TestContext.Current.CancellationToken));
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.InvalidSettings, "The connection string needs the database's name: Database=…"),
            await Open().TestAsync(incomplete, Password, TestContext.Current.CancellationToken));
        Assert.Empty(_secrets.Secrets);
        Assert.Empty(_tester.Tried);
    }

    [Fact]
    public async Task TheClientKeysPassword_NeverReachesTheSettingsFile()
    {
        const string Refusal = "SSL Password cannot be used: it would be saved in clear.";
        RemoteDatabaseSettings withKey = _server with { Parameters = "SSL Certificate=/c.pfx;SSL Password=KEYPASS" };

        Assert.Equal(
            new RemoteSaveResult(false, false, Refusal),
            await Open().SaveAsync(withKey, Password, TestContext.Current.CancellationToken));
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.InvalidSettings, Refusal),
            await Open().TestAsync(withKey, Password, TestContext.Current.CancellationToken));

        Assert.False(File.Exists(_workspace.Settings.SettingsPath));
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
    public async Task ARemovalThatCannotDeleteThePassword_ChangesNothingAndCanBeTriedAgain()
    {
        RemoteDatabaseService service = Open();
        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);
        _secrets.Failure = new SecretStoreException("locked");

        await Assert.ThrowsAsync<SecretStoreException>(() => service.RemoveAsync(TestContext.Current.CancellationToken));

        Assert.Equal(_server with { PasswordSaved = true }, service.Current);
        Assert.Equal(Password, PasswordIn(await service.GetConnectionStringAsync(TestContext.Current.CancellationToken)));

        _secrets.Failure = null;
        await service.RemoveAsync(TestContext.Current.CancellationToken);

        Assert.Null(service.Current);
        Assert.Empty(_secrets.Secrets);
    }

    /// <summary>
    /// As on a Linux without the keyring's command, where every call fails: keeping, then deleting.
    /// </summary>
    [Fact]
    public async Task AConnectionWhosePasswordWasNeverKept_CanAlwaysBeRemoved()
    {
        _secrets.Failure = new SecretStoreException("not installed");
        RemoteDatabaseService service = Open();
        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        await service.RemoveAsync(TestContext.Current.CancellationToken);

        Assert.Null(service.Current);
        Assert.Null(await service.GetConnectionStringAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// A password store that fails leaves a trace, and the trace is not the password.
    /// </summary>
    [Fact]
    public async Task WhatThePasswordStoreRefuses_IsLogged_WithoutAnythingOfTheConnection()
    {
        SecretStoreException locked = new("locked");
        _secrets.Failure = locked;
        RemoteDatabaseService service = Open();

        await service.SaveAsync(_server, Password, TestContext.Current.CancellationToken);

        LogEntry entry = Assert.Single(_log.Entries);
        Assert.Equal((LogLevel.Error, "Keeping the password failed", locked), (entry.Level, entry.Message, entry.Exception));
        Assert.DoesNotContain(Password, entry.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(_server.Host, entry.ToString(), StringComparison.Ordinal);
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

    private async Task<ISettingsService> EditSettingsAsync(string written, string edited)
    {
        string path = _workspace.Settings.SettingsPath;
        string file = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        Assert.Contains(written, file, StringComparison.Ordinal);
        await File.WriteAllTextAsync(
            path,
            file.Replace(written, edited, StringComparison.Ordinal),
            TestContext.Current.CancellationToken);

        return await ReopenSettingsAsync();
    }

    /// <summary>
    /// Reads the settings file as the next start of the application does.
    /// </summary>
    private async Task<ISettingsService> ReopenSettingsAsync()
    {
        SettingsService settings = new(_workspace.Location);
        Assert.Null(await settings.LoadAsync(TestContext.Current.CancellationToken));

        return settings;
    }

    private RemoteDatabaseService Open(ISettingsService? settings = null)
        => new(settings ?? _workspace.Settings, _secrets, _tester, _log.CreateLogger<RemoteDatabaseService>());
}
