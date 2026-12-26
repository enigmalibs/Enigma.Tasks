using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Changing the remote connection: nothing typed is lost, and the lists on screen are those of the connection
/// that is saved.
/// </summary>
public sealed class ConnectionEditorTests : IDisposable
{
    private static readonly RemoteDatabaseSettings Connection = new() { Host = "h", Database = "d", Username = "u", ProfileName = "Jo" };

    private readonly TempCore _core = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ConnectionEditor Editor => _core.Get<ConnectionEditor>();

    /// <inheritdoc />
    public void Dispose() => _core.Dispose();

    [Fact]
    public async Task SavingTheConnectionInUse_StoresWhatWasTyped_AndReadsTheListsAgain()
    {
        await UseRemoteAsync();
        TypeSomething();
        await _core.Server.InsertAsync("2", ListKind.List, new TaskList("Added elsewhere"), Token);

        RemoteSaveResult result = await Editor.SaveAsync(Connection, "secret", Token);

        Assert.True(result.Saved);
        Assert.Null(result.Unread);
        Assert.Equal("h", Editor.Current?.Host);
        Assert.Equal("Habits", Assert.Single((await StoredAsync("There")).Categories).Name);
        Assert.Equal(["Added elsewhere", "There"], _core.Lists.Entries.Select(entry => entry.List.Name).Order());
    }

    [Fact]
    public async Task SavingAConnectionThatCannotBeRead_IsSaved_AndSaysWhy()
    {
        await UseRemoteAsync();
        _core.RemoteRepository.Failure = "The server does not answer.";

        RemoteSaveResult result = await Editor.SaveAsync(Connection, "secret", Token);

        Assert.Equal((true, "The server does not answer."), (result.Saved, result.Unread));
        Assert.Empty(_core.Lists.Entries);
    }

    [Fact]
    public async Task SavingAConnectionThatIsNotInUse_LeavesTheListsAlone()
    {
        await _core.Store.CreateAsync("Here", Token);
        await _core.Lists.ReloadAsync(Token);
        WorkspaceEntry before = Assert.Single(_core.Lists.Entries);
        _core.RemoteRepository.Failure = "The server does not answer.";

        RemoteSaveResult result = await Editor.SaveAsync(Connection, "secret", Token);

        Assert.Equal((true, null), (result.Saved, result.Unread));
        Assert.Same(before, Assert.Single(_core.Lists.Entries));
    }

    [Fact]
    public async Task RemovingTheConnectionInUse_StoresWhatWasTyped()
    {
        await UseRemoteAsync();
        await Editor.SaveAsync(Connection, "secret", Token);
        TypeSomething();

        await Editor.RemoveAsync(Token);

        Assert.Null(Editor.Current);
        Assert.Equal("Habits", Assert.Single((await StoredAsync("There")).Categories).Name);
    }

    private async Task UseRemoteAsync()
    {
        await _core.Server.InsertAsync("1", ListKind.List, new TaskList("There"), Token);
        await _core.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token);
    }

    private void TypeSomething()
    {
        WorkspaceEntry open = _core.Lists.Entries.Single(entry => entry.List.Name == "There");
        _core.Lists.Open(open);
        _core.Get<ListOperations>().AddCategory(open.List, "Habits");
        _core.Lists.Touch();
    }

    private async Task<TaskList> StoredAsync(string name)
        => (await _core.Server.GetAllAsync(ListKind.List, Token)).Single(stored => stored.List.Name == name).List;
}
