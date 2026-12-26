using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The one truth about which lists exist, which one is open, and when a change is stored.
/// </summary>
public sealed class ActiveListServiceTests : IDisposable
{
    private readonly TempCore _core = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _core.Dispose();

    [Fact]
    public async Task ReloadAsync_ReadsTheListsByName_AndOpensNone()
    {
        await _core.Store.CreateAsync("Zanzibar", Token);
        await _core.Store.CreateAsync("Avignon", Token);
        int changes = 0;
        _core.Lists.EntriesChanged += (_, _) => changes++;

        await _core.Lists.ReloadAsync(Token);

        Assert.Equal(["Avignon", "Zanzibar"], Names(_core.Lists));
        Assert.Equal(1, changes);
        Assert.Null(_core.Lists.Current);
    }

    [Fact]
    public async Task ReloadAsync_KeepsTheOpenListOpen_UnlessItIsGone()
    {
        WorkspaceEntry open = await StartAsync("Judith");

        await _core.Lists.ReloadAsync(Token);
        Assert.Same(_core.Lists.Entries[0], _core.Lists.Current);
        Assert.Equal(open.Id, _core.Lists.Current?.Id);

        await _core.Elsewhere.DeleteAsync(open.Id, Token);
        await _core.Lists.ReloadAsync(Token);
        Assert.Null(_core.Lists.Current);
    }

    [Fact]
    public async Task RefreshAsync_StoresAPendingChangeBeforeReading()
    {
        WorkspaceEntry open = await StartAsync("Judith");
        int opened = 0;
        _core.Lists.CurrentChanged += (_, _) => opened++;
        open.List.Name = "Renommée";
        _core.Lists.Touch();

        await _core.Lists.RefreshAsync(Token);

        Assert.Equal(["Renommée"], await StoredNamesAsync());

        // Nobody else changed it, so the page showing it has nothing to rebuild.
        Assert.Same(open, _core.Lists.Current);
        Assert.Same(open, Assert.Single(_core.Lists.Entries));
        Assert.Equal(0, opened);
    }

    [Fact]
    public async Task RefreshAsync_KeepsAnOpenCatalogOpen()
    {
        await _core.Get<ICatalogStore>().CreateAsync("Holidays", Token);
        await _core.Catalogs.ReloadAsync(Token);
        await _core.Catalogs.RefreshAsync(Token);
        Assert.Null(_core.Catalogs.Current);

        _core.Catalogs.Open(_core.Catalogs.Entries[0]);
        await _core.Catalogs.RefreshAsync(Token);

        Assert.Equal("Holidays", _core.Catalogs.Current?.List.Name);
    }

    [Fact]
    public async Task Open_AnnouncesOnlyADifferentList()
    {
        WorkspaceEntry entry = await _core.Store.CreateAsync("Avignon", Token);
        List<WorkspaceEntry?> announced = [];
        _core.Lists.CurrentChanged += (_, _) => announced.Add(_core.Lists.Current);

        _core.Lists.Open(null);
        _core.Lists.Open(entry);
        _core.Lists.Open(entry);
        _core.Lists.Open(null);

        Assert.Equal([entry, null], announced);
    }

    [Fact]
    public async Task TrackAndForget_KeepTheListsSorted_AndCloseAForgottenOpenList()
    {
        int announced = 0;
        _core.Lists.EntriesChanged += (_, _) => announced++;
        WorkspaceEntry zebra = await _core.Store.CreateAsync("Zèbre", Token);
        WorkspaceEntry apple = await _core.Store.CreateAsync("Abricot", Token);

        _core.Lists.Track(zebra);
        _core.Lists.Track(apple);
        _core.Lists.Open(zebra);
        Assert.Equal(["Abricot", "Zèbre"], Names(_core.Lists));

        _core.Lists.Forget(zebra);
        Assert.Equal(["Abricot"], Names(_core.Lists));
        Assert.Null(_core.Lists.Current);
        Assert.Equal(3, announced);
    }

    [Fact]
    public async Task Resort_PutsARenamedListBackInOrder()
    {
        await StartAsync("Avignon", "Bordeaux");

        // Renaming goes through the entry the service holds: reading the lists builds fresh entries.
        await _core.Store.RenameAsync(_core.Lists.Entries[0], "Zanzibar", Token);
        _core.Lists.Resort();

        Assert.Equal(["Bordeaux", "Zanzibar"], Names(_core.Lists));
    }

    [Fact]
    public async Task Touch_SchedulesASaveAndAnnouncesTheList()
    {
        WorkspaceEntry open = await StartAsync("Essai");
        WorkspaceEntry? touched = null;
        _core.Lists.Touched += (_, entry) => touched = entry;

        open.List.Name = "Renommée";
        _core.Lists.Touch();
        await _core.Lists.FlushAsync(Token);

        Assert.Same(open, touched);
        Assert.Equal(["Renommée"], await StoredNamesAsync());
    }

    [Fact]
    public async Task Touch_WithNothingOpen_DoesNothing()
    {
        await _core.Store.CreateAsync("Essai", Token);
        await _core.Lists.ReloadAsync(Token);
        int touched = 0;
        _core.Lists.Touched += (_, _) => touched++;

        _core.Lists.Touch();

        Assert.Equal(0, touched);
        Assert.False(_core.Get<SaveScheduler>().HasPending);
    }

    /// <summary>
    /// A database that went away in between cannot be read again: the message does not say it was, and the log
    /// says why.
    /// </summary>
    [Fact]
    public async Task ReloadAfterAsync_SaysTheListsWereReadAgain_OnlyWhenTheyWere()
    {
        ListChangedElsewhereException refusal = new("It changed.", isGone: false);
        ILogger logger = _core.Log.CreateLogger("Lists");
        await _core.Server.InsertAsync("l-there", ListKind.List, new("There"), Token);
        await _core.Get<IDatabaseSwitcher>().UseAsync(Settings.DatabaseKind.Remote, Token);
        _core.Lists.Open(_core.Lists.Entries[0]);
        WorkspaceEntry? open = _core.Lists.Current;

        Assert.Equal(
            "It changed. The lists were read again.",
            await _core.Lists.ReloadAfterAsync(refusal, logger, Token));
        Assert.Empty(_core.Log.Entries);

        _core.RemoteRepository.Failure = "The server could not be reached.";
        Assert.Equal("It changed.", await _core.Lists.ReloadAfterAsync(refusal, logger, Token));
        Assert.Same(open, _core.Lists.Current);
        Assert.Equal("The server could not be reached.", Assert.Single(_core.Log.Entries).Exception?.Message);
    }

    private static IEnumerable<string> Names(IActiveListService lists) => lists.Entries.Select(entry => entry.List.Name);

    private async Task<IReadOnlyList<string>> StoredNamesAsync()
        => [.. (await _core.Elsewhere.GetAllAsync(ListKind.List, Token)).Select(stored => stored.List.Name)];

    /// <summary>
    /// Stores lists, reads them, and opens the first one.
    /// </summary>
    /// <param name="names">What the lists are called.</param>
    /// <returns>The open one.</returns>
    private async Task<WorkspaceEntry> StartAsync(params string[] names)
    {
        foreach (string name in names)
        {
            await _core.Store.CreateAsync(name, Token);
        }

        await _core.Lists.ReloadAsync(Token);
        _core.Lists.Open(_core.Lists.Entries[0]);

        return _core.Lists.Entries[0];
    }
}
