using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Moving from one database to the other: nothing typed is lost, and nothing read from one is saved to the other.
/// </summary>
public sealed class DatabaseSwitcherTests : IDisposable, IOpenPages
{
    private readonly TempCore _core;
    private readonly List<int> _left = [];

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public DatabaseSwitcherTests() => _core = new TempCore(services => services.AddSingleton<IOpenPages>(this));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IDatabaseSwitcher Switcher => _core.Get<IDatabaseSwitcher>();

    /// <inheritdoc />
    public void Dispose() => _core.Dispose();

    /// <summary>
    /// Keeps how many lists there still were.
    /// </summary>
    Task IOpenPages.LeaveAsync()
    {
        _left.Add(_core.Lists.Entries.Count);

        return Task.CompletedTask;
    }

    [Fact]
    public async Task APendingEdit_IsWrittenToTheDatabaseInUseBeforeTheSwitch()
    {
        WorkspaceEntry open = await StartAsync();
        _core.Get<ListOperations>().AddCategory(open.List, "Habits");
        _core.Lists.Touch();

        Assert.Null(await Switcher.UseAsync(DatabaseKind.Remote, Token));

        TaskList stored = Assert.Single(await _core.Elsewhere.GetAllAsync(ListKind.List, Token)).List;
        Assert.Equal("Habits", Assert.Single(stored.Categories).Name);
        Assert.Equal("There", Assert.Single(await _core.Server.GetAllAsync(ListKind.List, Token)).List.Name);
    }

    [Fact]
    public async Task TheOtherDatabasesListsAndCatalogs_AreShown_AndBackAgain()
    {
        await StartAsync();
        await _core.Server.InsertAsync("c-there", ListKind.Catalog, new TaskList("Catalog there"), Token);

        Assert.Null(await Switcher.UseAsync(DatabaseKind.Remote, Token));
        Assert.Equal(DatabaseKind.Remote, Switcher.Current);
        Assert.Equal(["There"], Names(_core.Lists));
        Assert.Null(_core.Lists.Current);
        Assert.Equal(["Catalog there"], Names(_core.Catalogs));

        Assert.Null(await Switcher.UseAsync(DatabaseKind.Local, Token));
        Assert.Equal(["Here"], Names(_core.Lists));
        Assert.Empty(_core.Catalogs.Entries);

        // The pages were left each time, once there was nothing to show on them.
        Assert.Equal([0, 0], _left);
    }

    [Fact]
    public async Task AServerThatFails_LeavesNoLists_AndTheLocalOnesUntouched()
    {
        await StartAsync();
        _core.RemoteRepository.Failure = "The server could not be reached.";

        Assert.Equal("The server could not be reached.", await Switcher.UseAsync(DatabaseKind.Remote, Token));

        Assert.Equal(DatabaseKind.Remote, Switcher.Current);
        Assert.Empty(_core.Lists.Entries);
        Assert.Empty(_core.Catalogs.Entries);
        Assert.Null(_core.Lists.Current);

        Assert.Null(await Switcher.UseAsync(DatabaseKind.Local, Token));
        Assert.Equal(["Here"], Names(_core.Lists));
    }

    /// <summary>
    /// What is still on screen while a slow server answers could be changed, and saved in the wrong place.
    /// </summary>
    [Fact]
    public async Task WhileTheServerIsRead_NoListOfTheOtherDatabaseIsLeft()
    {
        await StartAsync();
        TaskCompletionSource answer = new();
        _core.RemoteRepository.ReadGate = answer.Task;

        Task<string?> switching = Switcher.UseAsync(DatabaseKind.Remote, Token);
        Assert.Empty(_core.Lists.Entries);
        Assert.Null(_core.Lists.Current);
        Assert.False(switching.IsCompleted);

        answer.SetResult();
        Assert.Null(await switching);
        Assert.Equal(["There"], Names(_core.Lists));
    }

    [Fact]
    public async Task ARefreshThatWasRunning_DoesNotBringTheOldListsBack()
    {
        await StartAsync();
        await Switcher.UseAsync(DatabaseKind.Remote, Token);
        TaskCompletionSource answer = new();
        _core.RemoteRepository.ReadGate = answer.Task;
        Task refreshing = _core.Lists.RefreshAsync(Token);

        Assert.Null(await Switcher.UseAsync(DatabaseKind.Local, Token));
        answer.SetResult();
        await refreshing;

        Assert.Equal(["Here"], Names(_core.Lists));
    }

    [Fact]
    public async Task TheDatabaseInUse_IsNotReadAgain()
    {
        WorkspaceEntry open = await StartAsync();
        int changes = 0;
        _core.Lists.EntriesChanged += (_, _) => changes++;

        Assert.Null(await Switcher.UseAsync(DatabaseKind.Local, Token));

        Assert.Equal(0, changes);
        Assert.Same(open, _core.Lists.Current);
        Assert.Empty(_left);
    }

    /// <summary>
    /// The desktop has no page to leave, and registers nothing.
    /// </summary>
    [Fact]
    public async Task AnApplicationWithoutSuchPages_SwitchesAllTheSame()
    {
        using TempCore core = new();
        await core.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), Token);

        Assert.Null(await core.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token));

        Assert.Equal(["There"], Names(core.Lists));
    }

    private static IEnumerable<string> Names(IActiveListService lists) => lists.Entries.Select(entry => entry.List.Name);

    /// <summary>
    /// Puts a list in each database, and opens the local one.
    /// </summary>
    /// <returns>The open list.</returns>
    private async Task<WorkspaceEntry> StartAsync()
    {
        await _core.Store.CreateAsync("Here", Token);
        await _core.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), Token);
        await _core.Lists.ReloadAsync(Token);
        await _core.Catalogs.ReloadAsync(Token);
        _core.Lists.Open(_core.Lists.Entries[0]);

        return _core.Lists.Entries[0];
    }
}
