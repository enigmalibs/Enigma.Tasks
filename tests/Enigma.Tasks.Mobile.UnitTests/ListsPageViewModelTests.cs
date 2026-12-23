using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Lists page: one card per list, its progress, the empty state, and every command a card or the
/// page carries — answered through the dialog the way the overlay answers it.
/// </summary>
public sealed class ListsPageViewModelTests
{
    [Fact]
    public void WithNoList_ShowsTheEmptyState()
    {
        using TempApp app = new(RecordingNavigation.Register);

        ListsPageViewModel page = app.Get<ListsPageViewModel>();

        Assert.True(page.IsEmpty);
        Assert.Empty(page.Cards);
    }

    [Fact]
    public async Task AfterAReload_ShowsOneCardPerListWithItsProgress()
    {
        using TempApp app = new(RecordingNavigation.Register);
        app.AddList(TestLists.ReadJudithJson());
        ListsPageViewModel page = app.Get<ListsPageViewModel>();

        await app.Get<IActiveListService>().ReloadAsync(TestContext.Current.CancellationToken);

        ListCardViewModel card = Assert.Single(page.Cards);
        Assert.False(page.IsEmpty);
        Assert.Equal("Liste Judith", card.Name);
        Assert.Equal("80 / 94", card.ProgressText);
        Assert.Equal(80d / 94d * 100d, card.Percent, 6);
        Assert.False(card.IsComplete);
        Assert.Equal("Actions for Liste Judith", card.ActionsLabel);
    }

    [Fact]
    public async Task ATouchedList_RefreshesItsCard()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry entry = lists.Entries.Single();

        ListOperations.SetAllDone(entry.List, true);
        lists.Touch(entry);
        await lists.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal("94 / 94", page.Cards[0].ProgressText);
        Assert.True(page.Cards[0].IsComplete);
    }

    [Fact]
    public async Task NewList_AsksForANameCreatesTheListAndOpensIt()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = app.Get<ListsPageViewModel>();
        DialogService dialog = app.Get<DialogService>();

        Task running = page.NewListCommand.ExecuteAsync(null);
        Assert.True(dialog.IsPrompt);
        dialog.InputText = "Vacances d'été";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal("Vacances d'été", Assert.Single(page.Cards).Name);
        Assert.Equal(["Vacances d'été"], await app.StoredNamesAsync(ListKind.List));
        Assert.Equal("Vacances d'été", app.Get<IActiveListService>().Current?.List.Name);
        Assert.Equal([ShellPage.Checklist], ((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public async Task Catalogs_OpensTheCatalogsPage()
    {
        using TempApp app = new(RecordingNavigation.Register);

        await app.Get<ListsPageViewModel>().CatalogsCommand.ExecuteAsync(null);

        Assert.Equal([ShellPage.Catalogs], ((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public async Task NewList_Cancelled_CreatesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = app.Get<ListsPageViewModel>();

        Task running = page.NewListCommand.ExecuteAsync(null);
        app.Get<DialogService>().CancelCommand.Execute(null);
        await running;

        Assert.Empty(page.Cards);
        Assert.Empty(await app.StoredNamesAsync(ListKind.List));
        Assert.Empty(((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public async Task Open_OpensTheListAndShowsItsChecklist()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);

        await page.Cards[0].OpenCommand.ExecuteAsync(null);

        Assert.Same(page.Cards[0].Entry, app.Get<IActiveListService>().Current);
        Assert.Equal([ShellPage.Checklist], ((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public async Task Rename_StartsFromTheCurrentNameAndStoresTheNewOne()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task running = page.Cards[0].RenameCommand.ExecuteAsync(null);
        Assert.Equal("Liste Judith", dialog.InputText);
        dialog.InputText = "Valise de Judith";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal("Valise de Judith", Assert.Single(page.Cards).Name);
        Assert.Equal(["Valise de Judith"], await app.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task Rename_Cancelled_ChangesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);

        Task running = page.Cards[0].RenameCommand.ExecuteAsync(null);
        app.Get<DialogService>().TryCancel();
        await running;

        Assert.Equal("Liste Judith", page.Cards[0].Name);
        Assert.Equal(["Liste Judith"], await app.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task Duplicate_AddsACopyAndSaysSo()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);

        await page.Cards[0].DuplicateCommand.ExecuteAsync(null);

        Assert.Equal(["Liste Judith", "Liste Judith (copy)"], page.Cards.Select(card => card.Name));
        Assert.Equal("\"Liste Judith (copy)\" created.", app.Get<NotificationService>().Message);
        Assert.Equal(["Liste Judith", "Liste Judith (copy)"], await app.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task Delete_AsksFirstAndRemovesTheListOnlyWhenConfirmed()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task declined = page.Cards[0].DeleteCommand.ExecuteAsync(null);
        Assert.True(dialog.IsDestructive);
        Assert.Equal("Delete \"Liste Judith\"?", dialog.Title);
        dialog.CancelCommand.Execute(null);
        await declined;
        Assert.Single(page.Cards);

        Task confirmed = page.Cards[0].DeleteCommand.ExecuteAsync(null);
        dialog.ConfirmCommand.Execute(null);
        await confirmed;

        Assert.Empty(page.Cards);
        Assert.True(page.IsEmpty);
        Assert.Empty(await app.StoredNamesAsync(ListKind.List));
        Assert.Equal("\"Liste Judith\" deleted.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task Share_AsksForAName_AndBothCardsSaySo()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        ListCardViewModel card = Assert.Single(anna.Get<ListsPageViewModel>().Cards);
        DialogService dialog = anna.Get<DialogService>();
        Assert.Equal((true, false, "", false, "Delete"), Sharing(card));

        Task cancelled = card.ShareCommand.ExecuteAsync(null);
        Assert.Equal(("Share \"Groceries\" with", true), (dialog.Title, dialog.IsPrompt));
        dialog.CancelCommand.Execute(null);
        await cancelled;
        Assert.False(card.HasSharingText);
        Assert.False(anna.Get<NotificationService>().IsVisible);

        await ShareAsync(anna, card, " bob ");
        Assert.Equal((true, true, "Shared with Bob", true, "Delete"), Sharing(card));
        Assert.Equal("\"Groceries\" is now shared with Bob.", anna.Get<NotificationService>().Message);

        await bob.Get<IActiveListService>().RefreshAsync(TestContext.Current.CancellationToken);
        Assert.Equal(
            (false, false, "Shared by Anna", true, "Leave"),
            Sharing(Assert.Single(bob.Get<ListsPageViewModel>().Cards)));
    }

    [Fact]
    public async Task StopSharing_AsksFirst_ThenTakesTheListBack()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        ListCardViewModel card = Assert.Single(anna.Get<ListsPageViewModel>().Cards);
        DialogService dialog = anna.Get<DialogService>();
        await ShareAsync(anna, card, "Bob");

        Task declined = card.StopSharingCommand.ExecuteAsync(null);
        Assert.Equal(
            ("Stop sharing \"Groceries\"?", "Bob will no longer see it. It stays in your lists.", true),
            (dialog.Title, dialog.Message, dialog.IsDestructive));
        dialog.CancelCommand.Execute(null);
        await declined;
        Assert.True(card.CanStopSharing);

        Task confirmed = card.StopSharingCommand.ExecuteAsync(null);
        dialog.ConfirmCommand.Execute(null);
        await confirmed;

        Assert.Equal((true, false, "", false, "Delete"), Sharing(card));
        Assert.Empty(await bob.StoredNamesAsync(ListKind.List));
        Assert.Equal(["Groceries"], await anna.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task Leave_AsksItsOwnQuestion_AndTheOwnerKeepsTheList()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        await ShareAsync(anna, Assert.Single(anna.Get<ListsPageViewModel>().Cards), "Bob");
        await bob.Get<IActiveListService>().RefreshAsync(TestContext.Current.CancellationToken);
        ListsPageViewModel page = bob.Get<ListsPageViewModel>();
        DialogService dialog = bob.Get<DialogService>();

        Task leaving = Assert.Single(page.Cards).DeleteCommand.ExecuteAsync(null);
        Assert.Equal(
            ("Leave \"Groceries\"?", "It disappears from your lists and stays with Anna, who shared it."),
            (dialog.Title, dialog.Message));
        dialog.ConfirmCommand.Execute(null);
        await leaving;

        Assert.Empty(page.Cards);
        Assert.Equal("You left \"Groceries\".", bob.Get<NotificationService>().Message);
        Assert.Equal(["Groceries"], await anna.StoredNamesAsync(ListKind.List));

        // The owner's card follows at the next refresh.
        await anna.Get<IActiveListService>().RefreshAsync(TestContext.Current.CancellationToken);
        Assert.False(Assert.Single(anna.Get<ListsPageViewModel>().Cards).HasSharingText);
    }

    private static Task ShareAsync(TempApp app, ListCardViewModel card, string name)
    {
        DialogService dialog = app.Get<DialogService>();
        Task running = card.ShareCommand.ExecuteAsync(null);
        dialog.InputText = name;
        dialog.ConfirmCommand.Execute(null);

        return running;
    }

    private static (bool IsOwner, bool CanStopSharing, string Text, bool HasText, string DeleteLabel) Sharing(ListCardViewModel card)
        => (card.IsOwner, card.CanStopSharing, card.SharingText, card.HasSharingText, card.DeleteLabel);

    private static async Task<ListsPageViewModel> LoadJudithAsync(TempApp app)
    {
        app.AddList(TestLists.ReadJudithJson());
        ListsPageViewModel page = app.Get<ListsPageViewModel>();
        await app.Get<IActiveListService>().ReloadAsync(TestContext.Current.CancellationToken);

        return page;
    }
}
