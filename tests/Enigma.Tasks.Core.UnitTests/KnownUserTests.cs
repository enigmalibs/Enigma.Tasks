using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The person of a remote database, who is registered once and remembered for as long as they are there.
/// </summary>
public sealed class KnownUserTests : IDisposable
{
    private readonly TempDatabase _files = new();
    private readonly TracedServer _server;
    private readonly SqlListRepository _repository;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public KnownUserTests()
    {
        _server = new TracedServer(_files.File);
        _repository = new SqlListRepository(_server);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _files.Dispose();

    [Fact]
    public async Task OnlyTheFirstOperation_AsksWhoItIsFor()
    {
        await _repository.InsertAsync("one", ListKind.List, new TaskList("One"), Token);
        Assert.Equal(2, Registrations());

        await _repository.InsertAsync("two", ListKind.List, new TaskList("Two"), Token);
        Assert.Equal(UpdateResult.Saved, await _repository.UpdateAsync("two", new TaskList("Second"), 1, Token));
        Assert.Equal(["One", "Second"], await NamesAsync());
        Assert.True(await _repository.DeleteAsync("two", Token));
        Assert.Empty(await _repository.GetAllAsync(ListKind.Catalog, Token));

        Assert.Equal(2, Registrations());
    }

    [Fact]
    public async Task AnotherNameOrServer_IsAskedForAgain()
    {
        await _repository.InsertAsync("one", ListKind.List, new TaskList("Anna's"), Token);

        _server.UserName = "Bob";
        Assert.Empty(await NamesAsync());
        await _repository.InsertAsync("two", ListKind.List, new TaskList("Bob's"), Token);
        Assert.Equal(4, Registrations());

        _server.File += ".other";
        Assert.Empty(await NamesAsync());
        await _repository.InsertAsync("one", ListKind.List, new TaskList("Bob's, over there"), Token);
        Assert.Equal(6, Registrations());

        (_server.File, _server.UserName) = (_files.File, "Anna");
        Assert.Equal(["Anna's"], await NamesAsync());
    }

    [Fact]
    public async Task ADatabaseMadeAgain_KnowsThePersonAgain_WhenReading()
    {
        await _repository.InsertAsync("one", ListKind.List, new TaskList("Before"), Token);
        ForgetEverybody();

        // The same person, on another machine.
        await new SqlListRepository(new TracedServer(_files.File)).InsertAsync("two", ListKind.List, new TaskList("After"), Token);

        Assert.Equal(["After"], await NamesAsync());
        await _repository.InsertAsync("three", ListKind.List, new TaskList("Later"), Token);
        Assert.Equal(["After", "Later"], await NamesAsync());
    }

    [Fact]
    public async Task ADatabaseMadeAgain_KnowsThePersonAgain_WhenAdding()
    {
        await _repository.InsertAsync("one", ListKind.List, new TaskList("Before"), Token);
        ForgetEverybody();

        await _repository.InsertAsync("two", ListKind.List, TestLists.Sample(new SequentialIdGenerator()), Token);

        StoredList stored = Assert.Single(await _repository.GetAllAsync(ListKind.List, Token));
        Assert.Equal(TestLists.Sample(new SequentialIdGenerator()).Categories.Count, stored.List.Categories.Count);
        Assert.Equal((true, "Anna"), (stored.Sharing.IsOwner, stored.Sharing.OwnerName));
        Assert.Equal(4, Registrations());
    }

    [Fact]
    public async Task ARegistrationThatWasRolledBack_IsNotRemembered()
    {
        await _files.OpenAs("Bob").InsertAsync("taken", ListKind.List, new TaskList("Bob's"), Token);

        await Assert.ThrowsAsync<ListRefusedException>(
            () => _repository.InsertAsync("taken", ListKind.List, new TaskList("Anna's"), Token));
        await _repository.InsertAsync("free", ListKind.List, new TaskList("Anna's"), Token);

        Assert.Equal(4, Registrations());
        Assert.Equal(["Anna's"], await NamesAsync());
    }

    [Fact]
    public async Task AFileOnThisComputer_IsAlwaysAsked()
    {
        await _files.Repository.InsertAsync("one", ListKind.List, new TaskList("Before"), Token);
        ForgetEverybody();

        await _files.Repository.InsertAsync("two", ListKind.List, new TaskList("After"), Token);

        Assert.Equal("After", Assert.Single(await _files.Repository.GetAllAsync(ListKind.List, Token)).List.Name);
    }

    /// <summary>
    /// Counts the statements that register somebody: one adds them, one reads who they are.
    /// </summary>
    private int Registrations()
        => _server.Statements.Count(sql => sql.StartsWith("INSERT INTO users", StringComparison.Ordinal)
            || sql.StartsWith("SELECT id FROM users", StringComparison.Ordinal));

    private async Task<string[]> NamesAsync()
        => [.. (await _repository.GetAllAsync(ListKind.List, Token)).Select(stored => stored.List.Name).Order()];

    /// <summary>
    /// Empties the database, as dropping its tables and making them again does.
    /// </summary>
    private void ForgetEverybody()
    {
        using SqliteConnection connection = new($"Data Source={_files.File};Foreign Keys=True;Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "DELETE FROM users;";
        command.ExecuteNonQuery();
    }
}
