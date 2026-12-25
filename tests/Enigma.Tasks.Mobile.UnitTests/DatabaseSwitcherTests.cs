using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// Moving from one database to the other. A second file stands in for the server.
/// </summary>
public sealed class DatabaseSwitcherTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task APendingEdit_IsWrittenToTheDatabaseInUseBeforeTheSwitch()
    {
        using TempApp app = await StartAsync();
        WorkspaceEntry open = app.Get<IActiveListService>().Current!;
        app.Get<ListOperations>().AddCategory(open.List, "Habits");
        app.Get<IActiveListService>().Touch();

        Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token));

        Assert.Equal("Habits", Assert.Single((await app.LocalAsync(open.Id))!.Categories).Name);
        Assert.Equal("There", Assert.Single(await app.Server.GetAllAsync(ListKind.List, Token)).List.Name);
    }

    [Fact]
    public async Task TheOtherDatabasesListsAndCatalogs_AreShown_AndBackAgain()
    {
        using TempApp app = await StartAsync();
        await app.Server.InsertAsync("c-there", ListKind.Catalog, new TaskList("Catalog there"), Token);

        Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token));
        Assert.Equal(DatabaseKind.Remote, app.Get<IDatabaseSwitcher>().Current);
        Assert.Equal(["There"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
        Assert.Null(app.Get<IActiveListService>().Current);
        Assert.Equal([ShellPage.Lists, ShellPage.Catalogs], ((RecordingNavigation)app.Get<INavigationService>()).Resets);
        Assert.Equal(["Catalog there"], app.Get<IActiveCatalogService>().Entries.Select(entry => entry.List.Name));

        Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Local, Token));
        Assert.Equal(["Here"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
        Assert.Empty(app.Get<IActiveCatalogService>().Entries);
    }

    [Fact]
    public async Task AServerThatFails_LeavesNoLists_AndTheLocalOnesUntouched()
    {
        using TempApp app = await StartAsync();
        app.RemoteRepository.Failure = "The server could not be reached.";

        Assert.Equal("The server could not be reached.", await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token));

        Assert.Equal(DatabaseKind.Remote, app.Get<IDatabaseSwitcher>().Current);
        Assert.Empty(app.Get<IActiveListService>().Entries);
        Assert.Empty(app.Get<IActiveCatalogService>().Entries);
        Assert.Null(app.Get<IActiveListService>().Current);

        Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Local, Token));
        Assert.Equal(["Here"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
    }

    /// <summary>
    /// What is still on screen while a slow server answers could be changed, and saved in the wrong place.
    /// </summary>
    [Fact]
    public async Task WhileTheServerIsRead_NoListOfTheOtherDatabaseIsLeft()
    {
        using TempApp app = await StartAsync();
        TaskCompletionSource answer = new();
        app.RemoteRepository.ReadGate = answer.Task;

        Task<string?> switching = app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token);
        Assert.Empty(app.Get<IActiveListService>().Entries);
        Assert.Null(app.Get<IActiveListService>().Current);
        Assert.False(switching.IsCompleted);

        answer.SetResult();
        Assert.Null(await switching);
        Assert.Equal(["There"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task ARefreshThatWasRunning_DoesNotBringTheOldListsBack()
    {
        using TempApp app = await StartAsync();
        await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, Token);
        TaskCompletionSource answer = new();
        app.RemoteRepository.ReadGate = answer.Task;
        Task refreshing = app.Get<IActiveListService>().RefreshAsync(Token);

        Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Local, Token));
        answer.SetResult();
        await refreshing;

        Assert.Equal(["Here"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task TheDatabaseInUse_IsNotReadAgain()
    {
        using TempApp app = await StartAsync();
        WorkspaceEntry open = app.Get<IActiveListService>().Current!;
        int changes = 0;
        app.Get<IActiveListService>().EntriesChanged += (_, _) => changes++;

        Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Local, Token));

        Assert.Equal(0, changes);
        Assert.Same(open, app.Get<IActiveListService>().Current);
    }

    private static async Task<TempApp> StartAsync()
    {
        TempApp app = new(RecordingNavigation.Register);
        await app.Get<IWorkspaceStore>().CreateAsync("Here", Token);
        await app.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), Token);
        await app.Get<IActiveListService>().ReloadAsync(Token);
        await app.Get<IActiveCatalogService>().ReloadAsync(Token);
        app.Get<IActiveListService>().Open(app.Get<IActiveListService>().Entries[0]);

        return app;
    }
}
