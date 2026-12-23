using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The one truth about which lists exist and which one is open.
/// </summary>
public sealed class ActiveListServiceTests
{
    [Fact]
    public async Task ReloadAsync_ReadsTheListsAndOpensNone()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());
        IActiveListService lists = app.Get<IActiveListService>();
        int changes = 0;
        lists.EntriesChanged += (_, _) => changes++;

        await lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Liste Judith", Assert.Single(lists.Entries).List.Name);
        Assert.Equal(1, changes);
        Assert.Null(lists.Current);
    }

    [Fact]
    public async Task ReloadAsync_KeepsTheOpenListOpen_UnlessItIsGone()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());
        IActiveListService lists = app.Get<IActiveListService>();
        await lists.ReloadAsync(TestContext.Current.CancellationToken);
        WorkspaceEntry before = lists.Entries[0];
        lists.Open(before);

        await lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Same(lists.Entries[0], lists.Current);
        Assert.Equal(before.Id, lists.Current?.Id);

        await app.OpenElsewhere().DeleteAsync(before.Id, TestContext.Current.CancellationToken);
        await lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Null(lists.Current);
    }

    [Fact]
    public async Task RefreshAsync_StoresAPendingChangeBeforeReading()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());
        IActiveListService lists = app.Get<IActiveListService>();
        await lists.ReloadAsync(TestContext.Current.CancellationToken);
        WorkspaceEntry open = lists.Entries[0];
        lists.Open(open);
        int opened = 0;
        lists.CurrentChanged += (_, _) => opened++;
        open.List.Name = "Renommée";
        lists.Touch();

        await lists.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Renommée"], await app.StoredNamesAsync(ListKind.List));

        // Nobody else changed it, so the page showing it has nothing to rebuild.
        Assert.Same(open, lists.Current);
        Assert.Equal(0, opened);
    }

    [Fact]
    public async Task TrackAndForget_KeepTheListsSortedAndCloseAForgottenOpenList()
    {
        using TempApp app = new();
        IActiveListService lists = app.Get<IActiveListService>();
        IWorkspaceStore store = app.Get<IWorkspaceStore>();

        WorkspaceEntry zebra = await store.CreateAsync("Zèbre", TestContext.Current.CancellationToken);
        WorkspaceEntry apple = await store.CreateAsync("Abricot", TestContext.Current.CancellationToken);
        lists.Track(zebra);
        lists.Track(apple);
        lists.Open(zebra);

        Assert.Equal(["Abricot", "Zèbre"], lists.Entries.Select(entry => entry.List.Name));

        lists.Forget(zebra);

        Assert.Equal(["Abricot"], lists.Entries.Select(entry => entry.List.Name));
        Assert.Null(lists.Current);
    }

    [Fact]
    public async Task Touch_SchedulesASaveAndAnnouncesTheList()
    {
        using TempApp app = new();
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry entry = await app.Get<IWorkspaceStore>().CreateAsync("Essai", TestContext.Current.CancellationToken);
        lists.Track(entry);
        lists.Open(entry);
        WorkspaceEntry? touched = null;
        lists.Touched += (_, e) => touched = e;

        entry.List.Name = "Renommée";
        lists.Touch();
        await lists.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Same(entry, touched);
        Assert.Equal(["Renommée"], await app.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public void Open_RaisesCurrentChangedOnlyForADifferentList()
    {
        using TempApp app = new();
        IActiveListService lists = app.Get<IActiveListService>();
        int changes = 0;
        lists.CurrentChanged += (_, _) => changes++;

        lists.Open(null);

        Assert.Equal(0, changes);
    }
}
