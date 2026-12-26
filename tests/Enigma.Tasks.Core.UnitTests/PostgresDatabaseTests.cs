using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What the remote database says when it cannot be used. No test opens a connection: reading and writing
/// needs a server, which there is none of here.
/// </summary>
public sealed class PostgresDatabaseTests : IDisposable
{
    private const string NotSetUp =
        "The remote database is not set up, or its password has to be entered again: see the settings.";

    private const string NameNeeded =
        "Enter your name in the settings: it tells your lists from other people's in the remote database.";

    private static readonly RemoteDatabaseSettings _server = new()
    {
        Host = "db.example.org",
        Database = "tasks",
        Username = "alex",
    };

    private readonly TempWorkspace _workspace = new();
    private readonly RemoteDatabaseService _remote;
    private readonly PostgresDatabase _database;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public PostgresDatabaseTests()
    {
        _remote = new RemoteDatabaseService(_workspace.Settings, new RecordingSecretStore(), new ScriptedConnectionTester(), NullLogger<RemoteDatabaseService>.Instance);
        _database = new PostgresDatabase(_remote);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _workspace.Dispose();

    [Fact]
    public async Task APerson_IsRememberedForTheirNameAndTheirServer()
    {
        Assert.Null(_database.UserScope);

        await _remote.SaveAsync(_server with { ProfileName = "Anna" }, "secret", Token);
        object? anna = _database.UserScope;
        Assert.NotNull(anna);
        Assert.Equal(anna, _database.UserScope);

        await _remote.SaveAsync(_server with { ProfileName = "Bob" }, "secret", Token);
        object? bob = _database.UserScope;
        Assert.NotEqual(anna, bob);

        await _remote.SaveAsync(_server with { ProfileName = "Bob", Host = "other.example.org" }, "secret", Token);
        Assert.NotEqual(bob, _database.UserScope);
    }

    [Fact]
    public async Task NothingSaved_IsSaid_BeforeAnyNameIsAskedFor()
    {
        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => new SqlListRepository(_database).GetAllAsync(ListKind.List, Token));

        Assert.Equal(NotSetUp, refusal.Message);
    }

    [Fact]
    public async Task APasswordThatHasToBeEnteredAgain_IsSaid()
    {
        await _workspace.Settings.UpdateAsync(settings => settings with { RemoteDatabase = _server }, Token);

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => _database.UseAsync((_, _) => Task.FromResult(true), Token));

        Assert.Equal(NotSetUp, refusal.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("12345678901234567890123456789012345678901")]
    public async Task ASavedConnectionWithoutAUsableName_AsksForIt(string name)
    {
        await _remote.SaveAsync(_server with { ProfileName = name }, "hunter2", Token);

        Assert.Equal(NameNeeded, Assert.Throws<ListStorageException>(() => _database.UserName).Message);
    }

    [Fact]
    public async Task TheName_IsThatOfTheSavedConnection()
    {
        Assert.Equal(NameNeeded, Assert.Throws<ListStorageException>(() => _database.UserName).Message);

        await _remote.SaveAsync(_server with { ProfileName = "Anna" }, "hunter2", Token);

        Assert.Equal("Anna", _database.UserName);
    }

    [Fact]
    public async Task ParametersThatContradictTheLackOfAPool_AreAStorageFailure()
    {
        await _remote.SaveAsync(
            _server with { ProfileName = "Anna", Parameters = "Multiplexing=true" },
            "hunter2",
            Token);

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => _database.UseAsync((_, _) => Task.FromResult(true), Token));

        Assert.DoesNotContain("hunter2", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEngineFailure_IsTheConnectionTestsSentence()
    {
        AssertTranslated(
            "The server could not be reached. Check the host name, the port and the network.",
            new NpgsqlException("x", new SocketException((int)SocketError.HostNotFound)));
        AssertTranslated("The server did not answer in time.", new TimeoutException("x"));
        AssertTranslated(
            "The server refused this user name or password.",
            new PostgresException("x", "ERROR", "ERROR", PostgresErrorCodes.InvalidPassword));
        AssertTranslated(
            "The server answered: permission denied for table lists",
            new PostgresException("permission denied for table lists", "ERROR", "ERROR", PostgresErrorCodes.InsufficientPrivilege));

        static void AssertTranslated(string sentence, Exception exception)
        {
            ListStorageException translated = PostgresDatabase.Translate(exception);

            Assert.Equal(sentence, translated.Message);
            Assert.Same(exception, translated.InnerException);
        }
    }

    [Fact]
    public void TheVersionOfTheTables_HasToBeTheApplicationsOwn()
    {
        Assert.Null(PostgresDatabase.CheckVersion(2));
        Assert.Equal(
            "This database has no Enigma.Tasks tables yet. Run database/postgresql/create-database.sql on it, then try again.",
            PostgresDatabase.CheckVersion(null));
        Assert.Equal(
            "This database was prepared for another version of Enigma.Tasks (schema 1; this one needs 2). Create it again with database/postgresql/create-database.sql.",
            PostgresDatabase.CheckVersion(1));
    }
}
