using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The list actions' edges: pending saves, the open list, and failures reported rather than thrown.
/// </summary>
public sealed class ListActionsTests
{
    /// <summary>
    /// A tick a moment before the deletion leaves a save waiting; it must not bring the list back.
    /// </summary>
    [Fact]
    public async Task Delete_WithASaveStillPending_DoesNotResurrectTheList()
    {
        using TempApp app = new(RecordingNavigation.Register);
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry entry = (await app.Get<IListActions>().CreateAsync("Essai", TestContext.Current.CancellationToken))!;
        lists.Open(entry);
        lists.Touch();

        Assert.True(await app.Get<IListActions>().DeleteAsync(entry, TestContext.Current.CancellationToken));
        await Task.Delay(600, TestContext.Current.CancellationToken);

        Assert.Empty(await app.StoredNamesAsync(ListKind.List));
        Assert.Null(lists.Current);
        Assert.DoesNotContain(entry, lists.Entries);
    }

    [Fact]
    public async Task Rename_WithASaveStillPending_KeepsTheLatestState()
    {
        using TempApp app = new(RecordingNavigation.Register);
        IActiveListService lists = app.Get<IActiveListService>();
        IListActions actions = app.Get<IListActions>();
        WorkspaceEntry entry = (await actions.CreateAsync("Avant", TestContext.Current.CancellationToken))!;
        lists.Open(entry);
        entry.List.Categories.Add(new TaskCategory("c-x", "Ajoutée juste avant"));
        lists.Touch();

        Assert.True(await actions.RenameAsync(entry, "Après", TestContext.Current.CancellationToken));
        await Task.Delay(600, TestContext.Current.CancellationToken);

        TaskList stored = (await app.StoredAsync(ListKind.List, entry.Id))!;
        Assert.Equal("Après", stored.Name);
        Assert.Equal(["Ajoutée juste avant"], stored.Categories.Select(category => category.Name));
    }

    [Fact]
    public async Task Create_WhenTheDatabaseCannotBeOpened_ReportsInsteadOfThrowing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        app.BreakDatabase();

        WorkspaceEntry? entry = await app.Get<IListActions>().CreateAsync("Essai", TestContext.Current.CancellationToken);

        Assert.Null(entry);
        Assert.StartsWith("The list could not be created", app.Get<NotificationService>().Message, StringComparison.Ordinal);
        Assert.Empty(app.Get<IActiveListService>().Entries);
    }
}
