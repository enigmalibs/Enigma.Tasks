using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The setting decides which database is used, at each call. A second file stands in for the server.
/// </summary>
public sealed class ActiveListRepositoryTests : IDisposable
{
    private readonly TempWorkspace _workspace = new();
    private readonly TempDatabase _local = new();
    private readonly TempDatabase _remote = new();
    private readonly ActiveListRepository _active;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ActiveListRepositoryTests()
        => _active = new ActiveListRepository(_workspace.Settings, _local.Repository, _remote.Repository);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose()
    {
        _workspace.Dispose();
        _local.Dispose();
        _remote.Dispose();
    }

    [Fact]
    public async Task AList_LandsInTheDatabaseInUse()
    {
        await _active.InsertAsync("one", ListKind.List, new TaskList("Here"), Token);
        await UseAsync(DatabaseKind.Remote);
        await _active.InsertAsync("two", ListKind.List, new TaskList("There"), Token);

        Assert.Equal(["There"], await NamesAsync(_active));
        await UseAsync(DatabaseKind.Local);
        Assert.Equal(["Here"], await NamesAsync(_active));

        Assert.Equal(["Here"], await NamesAsync(_local.Repository));
        Assert.Equal(["There"], await NamesAsync(_remote.Repository));
    }

    [Fact]
    public async Task EveryOtherOperation_FollowsTheSettingToo()
    {
        await _local.Repository.InsertAsync("one", ListKind.List, new TaskList("Here"), Token);
        await _remote.Repository.InsertAsync("one", ListKind.List, new TaskList("There"), Token);
        await _remote.OpenAs("Bob").GetAllAsync(ListKind.List, Token);
        await UseAsync(DatabaseKind.Remote);

        Assert.Equal(UpdateResult.Saved, await _active.UpdateAsync("one", new TaskList("There 2"), version: 1, Token));
        Assert.Equal(ShareOutcome.Shared, (await _active.ShareAsync("one", "Bob", Token)).Outcome);
        Assert.Single(await _remote.OpenAs("Bob").GetAllAsync(ListKind.List, Token));
        Assert.True(await _active.StopSharingAsync("one", Token));
        Assert.Empty(await _remote.OpenAs("Bob").GetAllAsync(ListKind.List, Token));
        Assert.True(await _active.DeleteAsync("one", Token));

        Assert.Empty(await NamesAsync(_remote.Repository));
        Assert.Equal(["Here"], await NamesAsync(_local.Repository));
    }

    private static async Task<IEnumerable<string>> NamesAsync(IListRepository repository)
        => (await repository.GetAllAsync(ListKind.List, Token)).Select(stored => stored.List.Name);

    private Task UseAsync(DatabaseKind kind)
        => _workspace.Settings.UpdateAsync(settings => settings with { Database = kind }, Token);
}
