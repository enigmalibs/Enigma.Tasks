using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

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
        WorkspaceEntry open = app.Lists.Current!;
        app.Operations.AddCategory(open.List, "Habits");
        app.Lists.Touch();

        Assert.Null(await app.Switcher.UseAsync(DatabaseKind.Remote, Token));

        Assert.Equal("Habits", Assert.Single((await app.StoredAsync(open.Id))!.Categories).Name);
        Assert.Equal("There", Assert.Single(await app.Server.GetAllAsync(ListKind.List, Token)).List.Name);
    }

    [Fact]
    public async Task TheOtherDatabasesListsAndCatalogs_AreShown_AndBackAgain()
    {
        using TempApp app = await StartAsync();
        await app.Server.InsertAsync("c-there", ListKind.Catalog, new TaskList("Catalog there"), Token);

        Assert.Null(await app.Switcher.UseAsync(DatabaseKind.Remote, Token));
        Assert.Equal(DatabaseKind.Remote, app.Switcher.Current);
        Assert.Equal(["There"], app.Lists.Entries.Select(entry => entry.List.Name));
        Assert.Equal("There", app.Lists.Current?.List.Name);
        Assert.Equal(["Catalog there"], app.Catalogs.Entries.Select(entry => entry.List.Name));

        Assert.Null(await app.Switcher.UseAsync(DatabaseKind.Local, Token));
        Assert.Equal(["Here"], app.Lists.Entries.Select(entry => entry.List.Name));
        Assert.Empty(app.Catalogs.Entries);
    }

    [Fact]
    public async Task AServerThatFails_LeavesNoLists_AndTheLocalOnesUntouched()
    {
        using TempApp app = await StartAsync();
        string? open = app.Lists.Current?.Id;
        app.RemoteRepository.Failure = "The server could not be reached.";

        Assert.Equal("The server could not be reached.", await app.Switcher.UseAsync(DatabaseKind.Remote, Token));

        Assert.Equal(DatabaseKind.Remote, app.Switcher.Current);
        Assert.Empty(app.Lists.Entries);
        Assert.Empty(app.Catalogs.Entries);
        Assert.Null(app.Lists.Current);

        // The list that was open opens again.
        Assert.Null(await app.Switcher.UseAsync(DatabaseKind.Local, Token));
        Assert.Equal(open, app.Lists.Current?.Id);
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

        Task<string?> switching = app.Switcher.UseAsync(DatabaseKind.Remote, Token);
        Assert.Empty(app.Lists.Entries);
        Assert.Null(app.Lists.Current);
        Assert.False(switching.IsCompleted);

        answer.SetResult();
        Assert.Null(await switching);
        Assert.Equal(["There"], app.Lists.Entries.Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task ARefreshThatWasRunning_DoesNotBringTheOldListsBack()
    {
        using TempApp app = await StartAsync();
        await app.Switcher.UseAsync(DatabaseKind.Remote, Token);
        TaskCompletionSource answer = new();
        app.RemoteRepository.ReadGate = answer.Task;
        Task refreshing = app.Lists.RefreshAsync(Token);

        Assert.Null(await app.Switcher.UseAsync(DatabaseKind.Local, Token));
        answer.SetResult();
        await refreshing;

        Assert.Equal(["Here"], app.Lists.Entries.Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task TheDatabaseInUse_IsNotReadAgain()
    {
        using TempApp app = await StartAsync();
        WorkspaceEntry open = app.Lists.Current!;
        int changes = 0;
        app.Lists.EntriesChanged += (_, _) => changes++;

        Assert.Null(await app.Switcher.UseAsync(DatabaseKind.Local, Token));

        Assert.Equal(0, changes);
        Assert.Same(open, app.Lists.Current);
    }

    private static async Task<TempApp> StartAsync()
    {
        TempApp app = new(TimeSpan.FromMinutes(1));
        await app.Store.CreateAsync("Here", Token);
        await app.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), Token);
        await app.Lists.ReloadAsync(Token);
        await app.Catalogs.ReloadAsync(Token);

        return app;
    }
}
