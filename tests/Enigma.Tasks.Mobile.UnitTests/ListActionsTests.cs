using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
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

    [Theory]
    [InlineData("Ana", "Nobody called \"Ana\" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.")]
    [InlineData("anna", "That is you: type the other person's name.")]
    public async Task Share_WithANameThatCannotBe_SaysWhy(string name, string message)
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        WorkspaceEntry entry = anna.Get<IActiveListService>().Entries.Single();

        Assert.False(await anna.Get<IListActions>().ShareAsync(entry, name, TestContext.Current.CancellationToken));

        Assert.Equal(message, anna.Get<NotificationService>().Message);
        Assert.False(entry.Sharing.IsShared);
    }

    [Fact]
    public async Task Share_ASecondTime_OrByAMember_SaysSo()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        WorkspaceEntry entry = anna.Get<IActiveListService>().Entries.Single();
        Assert.True(await anna.Get<IListActions>().ShareAsync(entry, "Bob", TestContext.Current.CancellationToken));

        Assert.True(await anna.Get<IListActions>().ShareAsync(entry, "BOB", TestContext.Current.CancellationToken));
        Assert.Equal("\"Groceries\" is already shared with BOB.", anna.Get<NotificationService>().Message);

        await bob.Get<IActiveListService>().RefreshAsync(TestContext.Current.CancellationToken);
        WorkspaceEntry theirs = bob.Get<IActiveListService>().Entries.Single();
        Assert.False(await bob.Get<IListActions>().ShareAsync(theirs, "Anna", TestContext.Current.CancellationToken));
        Assert.Equal("Only the person who shared it can share it further.", bob.Get<NotificationService>().Message);
        Assert.False(await bob.Get<IListActions>().StopSharingAsync(theirs, TestContext.Current.CancellationToken));
        Assert.Equal("\"Groceries\" is not yours any more.", bob.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task Share_StopSharingAndLeave_WhenTheServerFails_SaySo()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        IListActions actions = anna.Get<IListActions>();
        WorkspaceEntry entry = anna.Get<IActiveListService>().Entries.Single();
        await actions.ShareAsync(entry, "Bob", TestContext.Current.CancellationToken);
        await bob.Get<IActiveListService>().RefreshAsync(TestContext.Current.CancellationToken);
        anna.RemoteRepository.Failure = "The server could not be reached.";
        bob.RemoteRepository.Failure = "The server could not be reached.";

        Assert.False(await actions.StopSharingAsync(entry, TestContext.Current.CancellationToken));
        Assert.Equal("The server could not be reached.", anna.Get<NotificationService>().Message);
        Assert.True(entry.Sharing.IsShared);

        anna.Get<NotificationService>().Dismiss();
        Assert.False(await actions.ShareAsync(entry, "Bob", TestContext.Current.CancellationToken));
        Assert.Equal("The server could not be reached.", anna.Get<NotificationService>().Message);

        WorkspaceEntry theirs = bob.Get<IActiveListService>().Entries.Single();
        Assert.False(await bob.Get<IListActions>().DeleteAsync(theirs, TestContext.Current.CancellationToken));
        Assert.Equal("\"Groceries\" could not be left: The server could not be reached.", bob.Get<NotificationService>().Message);
        Assert.Same(theirs, bob.Get<IActiveListService>().Entries.Single());
    }

    [Fact]
    public async Task Share_OnThePhone_SaysWhatSharingNeeds()
    {
        using TempApp app = new(RecordingNavigation.Register);
        IListActions actions = app.Get<IListActions>();
        WorkspaceEntry entry = (await actions.CreateAsync("Groceries", TestContext.Current.CancellationToken))!;

        Assert.False(await actions.ShareAsync(entry, "Bob", TestContext.Current.CancellationToken));

        Assert.StartsWith("Nobody called \"Bob\" uses this database yet.", app.Get<NotificationService>().Message, StringComparison.Ordinal);
    }
}
