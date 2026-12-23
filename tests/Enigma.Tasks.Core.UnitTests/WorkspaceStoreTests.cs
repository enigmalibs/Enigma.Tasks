using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The lists the application works on: what is kept, what is refused, and what is handed back.
/// </summary>
public sealed class WorkspaceStoreTests : IDisposable
{
    private readonly TempWorkspace _workspace = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IWorkspaceStore Store => _workspace.Store;

    /// <inheritdoc />
    public void Dispose() => _workspace.Dispose();

    [Fact]
    public async Task CreateAsync_KeepsTheList()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Liste Judith", Token);

        WorkspaceEntry stored = Assert.Single(await ReloadAsync());
        Assert.Equal(entry.Id, stored.Id);
        Assert.Equal("Liste Judith", stored.List.Name);
    }

    [Fact]
    public async Task CreateAsync_AcceptsTwoListsOfTheSameName()
    {
        WorkspaceEntry first = await Store.CreateAsync("Vacances", Token);
        WorkspaceEntry second = await Store.CreateAsync("Vacances", Token);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, (await ReloadAsync()).Count);
    }

    [Fact]
    public async Task SaveAsync_StoresWhatTheListHoldsNow()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Essai", Token);

        _workspace.Operations.AddCategory(entry.List, "Habits");
        await Store.SaveAsync(entry, Token);

        Assert.Equal("Habits", Assert.Single(await ReloadAsync()).List.Categories[0].Name);
    }

    [Fact]
    public async Task LoadAsync_ReadsEveryListOrderedByName()
    {
        await Store.CreateAsync("Zanzibar", Token);
        await Store.CreateAsync("Avignon", Token);
        await Store.CreateAsync("montréal", Token);

        Assert.Equal(["Avignon", "montréal", "Zanzibar"], (await ReloadAsync()).Select(entry => entry.List.Name));
    }

    /// <summary>
    /// The compatibility claim, end to end: a file the web app wrote goes in and comes back out of it
    /// byte for byte.
    /// </summary>
    [Fact]
    public async Task ImportThenExport_OfAWebAppFile_GivesTheSameFile()
    {
        string source = TestLists.JudithJsonPath;
        string before = await File.ReadAllTextAsync(source, Token);
        string json = Path.Combine(_workspace.Installation, "exports", "liste-judith.json");
        string markdown = Path.Combine(_workspace.Installation, "exports", "liste-judith.md");

        await Store.ImportAsync(source, Token);
        TaskList stored = Assert.Single(await ReloadAsync()).List;
        await Store.ExportAsync(stored, json, ListFormat.Json, Token);
        await Store.ExportAsync(stored, markdown, ListFormat.Markdown, Token);

        Assert.Equal(before.TrimEnd('\n'), await File.ReadAllTextAsync(json, Token));
        Assert.StartsWith(
            "# Liste Judith\n\n## Habits\n",
            await File.ReadAllTextAsync(markdown, Token),
            StringComparison.Ordinal);
        Assert.Equal(before, await File.ReadAllTextAsync(source, Token));
    }

    [Fact]
    public async Task ImportAsync_ReadsAMarkdownFile()
    {
        WorkspaceEntry entry = await Store.ImportAsync(TestLists.JudithMarkdownPath, Token);

        Assert.Equal("Liste Judith", entry.List.Name);
        Assert.Equal(87, ListProgress.Of(Assert.Single(await ReloadAsync()).List).Total);
    }

    [Fact]
    public async Task Streams_CarryAListInAndOut_AndAreLeftOpen()
    {
        using MemoryStream source = new(await File.ReadAllBytesAsync(TestLists.JudithJsonPath, Token));
        WorkspaceEntry entry = await Store.ImportAsync(source, Token);

        using MemoryStream destination = new();
        await Store.ExportAsync(entry.List, destination, ListFormat.Json, Token);

        Assert.Equal(TestLists.ReadJudithJson().TrimEnd('\n'), Encoding.UTF8.GetString(destination.ToArray()));
        Assert.True(source.CanRead);
        Assert.True(destination.CanWrite);
    }

    [Fact]
    public async Task ImportAsync_RefusesAFileTooLargeToBeAList()
    {
        string path = Path.Combine(_workspace.Installation, "video.json");
        await File.WriteAllBytesAsync(path, new byte[WorkspaceStore.MaxImportBytes + 1], Token);

        ListValidationException refusal = await Assert.ThrowsAsync<ListValidationException>(
            () => Store.ImportAsync(path, Token));

        Assert.Contains("too large", refusal.Message, StringComparison.Ordinal);
        Assert.Empty(await ReloadAsync());
    }

    [Fact]
    public async Task ImportTextAsync_TakesAPastedList()
    {
        await Store.ImportTextAsync("# Collée\n\n## Une\n\n- [x] A\n", Token);

        TaskList stored = Assert.Single(await ReloadAsync()).List;
        Assert.Equal("Collée", stored.Name);
        Assert.True(stored.Categories[0].Items[0].Done);
    }

    [Fact]
    public async Task ImportTextAsync_OfSomethingThatIsNotAList_ThrowsAndStoresNothing()
    {
        await Assert.ThrowsAsync<ListValidationException>(() => Store.ImportTextAsync("bonjour", Token));

        Assert.Empty(await ReloadAsync());
    }

    [Fact]
    public async Task DuplicateAsync_CopiesTheListWithFreshIdentifiers()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Voyage", Token);
        TaskCategory category = _workspace.Operations.AddCategory(entry.List, "Habits");
        _workspace.Operations.AddItem(entry.List, category.Id, "Bodys");
        await Store.SaveAsync(entry, Token);

        WorkspaceEntry copy = await Store.DuplicateAsync(entry, Token);

        Assert.Equal("Voyage (copy)", copy.List.Name);
        Assert.Equal("Bodys", copy.List.Categories[0].Items[0].Text);
        Assert.NotEqual(entry.List.Categories[0].Id, copy.List.Categories[0].Id);
        Assert.Equal(["Voyage", "Voyage (copy)"], (await ReloadAsync()).Select(stored => stored.List.Name));
    }

    [Fact]
    public async Task RenameAsync_KeepsTheIdentity()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Avant", Token);

        Assert.True(await Store.RenameAsync(entry, "  Après le voyage ", Token));

        WorkspaceEntry stored = Assert.Single(await ReloadAsync());
        Assert.Equal(entry.Id, stored.Id);
        Assert.Equal("Après le voyage", stored.List.Name);
    }

    [Fact]
    public async Task RenameAsync_RefusesANameThatChangesNothing()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Essai", Token);

        Assert.False(await Store.RenameAsync(entry, "  Essai  ", Token));
        Assert.False(await Store.RenameAsync(entry, "   ", Token));
        Assert.Equal("Essai", entry.List.Name);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheListForGood()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Essai", Token);

        Assert.True(await Store.DeleteAsync(entry, Token));
        Assert.False(await Store.DeleteAsync(entry, Token));

        // The save that was still waiting when it was deleted.
        await Store.SaveAsync(entry, Token);
        Assert.Empty(await ReloadAsync());
    }

    [Fact]
    public async Task SaveAsync_AfterSomebodyElseChangedTheList_ThrowsAndWritesNothing()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Trip", Token);
        IWorkspaceStore elsewhere = _workspace.OpenStore();
        await elsewhere.RenameAsync(Assert.Single(await elsewhere.LoadAsync(Token)), "Their trip", Token);

        _workspace.Operations.AddCategory(entry.List, "Mine");
        ListChangedElsewhereException refusal = await Assert.ThrowsAsync<ListChangedElsewhereException>(
            () => Store.SaveAsync(entry, Token));

        Assert.False(refusal.IsGone);
        Assert.Equal("Someone else changed \"Trip\" in the meantime, so your last change was not saved.", refusal.Message);

        // Still refused: only reading the lists again helps.
        await Assert.ThrowsAsync<ListChangedElsewhereException>(() => Store.SaveAsync(entry, Token));
        TaskList stored = Assert.Single(await ReloadAsync()).List;
        Assert.Equal("Their trip", stored.Name);
        Assert.Empty(stored.Categories);
    }

    [Fact]
    public async Task SaveAsync_AfterSomebodyElseDeletedTheList_SaysItIsGone()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Trip", Token);
        IWorkspaceStore elsewhere = _workspace.OpenStore();
        await elsewhere.DeleteAsync(Assert.Single(await elsewhere.LoadAsync(Token)), Token);

        ListChangedElsewhereException refusal = await Assert.ThrowsAsync<ListChangedElsewhereException>(
            () => Store.SaveAsync(entry, Token));

        Assert.True(refusal.IsGone);
        Assert.Equal("\"Trip\" is not there any more: it was deleted, or is no longer shared with you.", refusal.Message);
        Assert.Empty(await ReloadAsync());
    }

    [Fact]
    public async Task TryRefreshFrom_KeepsAnEntryOnlyWhenTheListIsAsItWas()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Trip", Token);

        Assert.True(entry.TryRefreshFrom(Assert.Single(await ReloadAsync())));
        Assert.False(entry.TryRefreshFrom(await Store.CreateAsync("Trip", Token)));

        // The same content at another version: somebody changed it and changed it back.
        IWorkspaceStore elsewhere = _workspace.OpenStore();
        WorkspaceEntry theirs = (await elsewhere.LoadAsync(Token)).Single(stored => stored.Id == entry.Id);
        await elsewhere.SaveAsync(theirs, Token);
        Assert.False(entry.TryRefreshFrom(theirs));

        // A change that was never stored.
        WorkspaceEntry read = (await ReloadAsync()).Single(stored => stored.Id == entry.Id);
        theirs.List.Name = "Not stored";
        Assert.False(theirs.TryRefreshFrom(read));
    }

    [Fact]
    public async Task ASnapshotAndItsEntry_AreSavedOneAfterTheOther()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Trip", Token);
        entry.List.Name = "Trip 2";
        WorkspaceEntry snapshot = entry.Snapshot();
        entry.List.Name = "Trip 3";

        await Store.SaveAsync(snapshot, Token);
        Assert.Equal("Trip 2", Assert.Single(await ReloadAsync()).List.Name);

        await Store.SaveAsync(entry, Token);
        Assert.Equal("Trip 3", Assert.Single(await ReloadAsync()).List.Name);
    }

    [Fact]
    public async Task SavesOfOneEntry_AtTheSameTime_AllPass()
    {
        WorkspaceEntry entry = await Store.CreateAsync("Trip", Token);

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Store.SaveAsync(entry, Token)));

        Assert.Equal("Trip", Assert.Single(await ReloadAsync()).List.Name);
    }

    [Fact]
    public async Task Sharing_IsKeptOnTheEntry()
    {
        IWorkspaceStore anna = OpenAs("Anna");
        IWorkspaceStore bob = OpenAs("Bob");
        await bob.LoadAsync(Token);
        WorkspaceEntry entry = await anna.CreateAsync("Groceries", Token);
        Assert.Same(ListSharing.Private, entry.Sharing);

        Assert.Equal(ShareOutcome.UnknownUser, (await anna.ShareAsync(entry, "Zoe", Token)).Outcome);
        Assert.False(entry.Sharing.IsShared);

        Assert.Equal(ShareOutcome.Shared, (await anna.ShareAsync(entry, "Bob", Token)).Outcome);
        Assert.Equal(["Bob"], entry.Sharing.Members);
        Assert.Equal(["Bob"], entry.Snapshot().Sharing.Members);

        WorkspaceEntry theirs = Assert.Single(await bob.LoadAsync(Token));
        Assert.False(theirs.Sharing.IsOwner);
        Assert.Equal("Anna", theirs.Sharing.OwnerName);
        Assert.False(await bob.StopSharingAsync(theirs, Token));

        Assert.True(await anna.StopSharingAsync(entry, Token));
        Assert.False(entry.Sharing.IsShared);
        Assert.Empty(await bob.LoadAsync(Token));
    }

    private IWorkspaceStore OpenAs(string userName)
        => new WorkspaceStore(
            new SqlListRepository(new SqliteDatabase(_workspace.Location.DatabasePath, userName)),
            _workspace.Operations,
            new ListTextReader(_workspace.Json, new MarkdownListSerializer(_workspace.Operations)));

    private Task<IReadOnlyList<WorkspaceEntry>> ReloadAsync() => _workspace.OpenStore().LoadAsync(Token);
}
