using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Catalogs page: one card per catalog with its item count, the empty state, and every command
/// the page or a card carries — answered through the dialog the way the overlay answers it.
/// </summary>
public sealed class CatalogsPageViewModelTests
{
    internal const string Holidays = """
        {
          "schemaVersion": 1,
          "name": "Holidays",
          "categories": [
            { "name": "Papers", "items": [ { "text": "Passport" } ] },
            { "name": "Clothes", "items": [ { "text": "Socks" }, { "text": "Shirts" } ] }
          ]
        }
        """;

    internal const string Picnic = """
        { "schemaVersion": 1, "name": "Picnic", "categories": [ { "name": "Food", "items": [ { "text": "Bread" } ] } ] }
        """;

    [Fact]
    public void WithNoCatalog_ShowsTheEmptyState()
    {
        using TempApp app = new(RecordingNavigation.Register);

        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();

        Assert.True(page.IsEmpty);
        Assert.Empty(page.Cards);
    }

    [Fact]
    public async Task AfterAReload_ShowsOneCardPerCatalogWithItsItemCount()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays, Picnic);

        Assert.False(page.IsEmpty);
        Assert.Equal(["Holidays", "Picnic"], page.Cards.Select(card => card.Name));
        Assert.Equal("3 items", page.Cards[0].ItemCountText);
        Assert.Equal("1 item", page.Cards[1].ItemCountText);
        Assert.Equal("Actions for Holidays", page.Cards[0].ActionsLabel);
    }

    [Fact]
    public async Task AnEditedCatalog_RefreshesItsCard()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);
        await page.Cards[0].OpenCommand.ExecuteAsync(null);
        ICatalogEditor editor = app.Get<ICatalogEditor>();

        editor.AddItem(app.Get<IActiveCatalogService>().Current!.List.Categories[0], "Tickets");

        Assert.Equal("4 items", page.Cards[0].ItemCountText);
    }

    [Fact]
    public async Task Open_OpensTheCatalogAndShowsItsEditor()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);

        await page.Cards[0].OpenCommand.ExecuteAsync(null);

        Assert.Same(page.Cards[0].Entry, app.Get<IActiveCatalogService>().Current);
        Assert.Null(app.Get<IActiveListService>().Current);
        Assert.Equal([ShellPage.Catalog], Pushed(app));
    }

    [Fact]
    public async Task NewCatalog_AsksForANameCreatesTheFileInTheCatalogFolderAndOpensIt()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();
        DialogService dialog = app.Get<DialogService>();

        Task running = page.NewCatalogCommand.ExecuteAsync(null);
        Assert.True(dialog.IsPrompt);
        Assert.Equal("New catalog", dialog.Title);
        dialog.InputText = "Vacances";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal("Vacances", Assert.Single(page.Cards).Name);
        Assert.Equal(["Vacances"], await app.StoredNamesAsync(ListKind.Catalog));
        Assert.Empty(await app.StoredNamesAsync(ListKind.List));
        Assert.Empty(app.Get<IActiveListService>().Entries);
        Assert.Equal([ShellPage.Catalog], Pushed(app));
    }

    [Fact]
    public async Task NewCatalog_Cancelled_CreatesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();
        DialogService dialog = app.Get<DialogService>();

        Task running = page.NewCatalogCommand.ExecuteAsync(null);
        dialog.CancelCommand.Execute(null);
        await running;

        Assert.Empty(page.Cards);
        Assert.Empty(await app.StoredNamesAsync(ListKind.Catalog));
        Assert.Empty(Pushed(app));
    }

    [Fact]
    public async Task Rename_StartsFromTheCurrentNameAndStoresTheNewOne()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);
        DialogService dialog = app.Get<DialogService>();

        Task running = page.Cards[0].RenameCommand.ExecuteAsync(null);
        Assert.Equal("Rename the catalog", dialog.Title);
        Assert.Equal("Holidays", dialog.InputText);
        dialog.InputText = "Summer";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal("Summer", page.Cards[0].Name);
        Assert.Equal(["Summer"], await app.StoredNamesAsync(ListKind.Catalog));
    }

    [Fact]
    public async Task Rename_Cancelled_ChangesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);
        DialogService dialog = app.Get<DialogService>();

        Task running = page.Cards[0].RenameCommand.ExecuteAsync(null);
        dialog.InputText = "Summer";
        dialog.CancelCommand.Execute(null);
        await running;

        Assert.Equal("Holidays", page.Cards[0].Name);
        Assert.Equal(["Holidays"], await app.StoredNamesAsync(ListKind.Catalog));
    }

    [Fact]
    public async Task Duplicate_AddsACopyAndSaysSo()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);

        await page.Cards[0].DuplicateCommand.ExecuteAsync(null);

        Assert.Equal(["Holidays", "Holidays (copy)"], page.Cards.Select(card => card.Name));
        Assert.Equal("\"Holidays (copy)\" created.", app.Get<NotificationService>().Message);
        Assert.Equal(["Holidays", "Holidays (copy)"], await app.StoredNamesAsync(ListKind.Catalog));
    }

    [Fact]
    public async Task Delete_AsksFirstAndRemovesTheCatalogOnlyWhenConfirmed()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);
        DialogService dialog = app.Get<DialogService>();

        Task declined = page.Cards[0].DeleteCommand.ExecuteAsync(null);
        Assert.True(dialog.IsDestructive);
        Assert.Equal("Delete \"Holidays\"?", dialog.Title);
        dialog.CancelCommand.Execute(null);
        await declined;
        Assert.Single(page.Cards);

        Task confirmed = page.Cards[0].DeleteCommand.ExecuteAsync(null);
        dialog.ConfirmCommand.Execute(null);
        await confirmed;

        Assert.True(page.IsEmpty);
        Assert.Empty(await app.StoredNamesAsync(ListKind.Catalog));
        Assert.Equal("\"Holidays\" deleted.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task Export_WritesTheCatalogAsAListFile()
    {
        FakeFilePicker picker = new() { SaveTarget = new InMemoryFile("holidays.json") };
        using TempApp app = new(picker.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);

        await page.Cards[0].ExportCommand.ExecuteAsync(null);

        Assert.Equal("holidays.json", picker.SuggestedName);
        Assert.Equal(
            Encoding.UTF8.GetBytes(ListJsonSerializer.Serialize(page.Cards[0].Entry.List)),
            picker.SaveTarget.Content);
        Assert.Equal("\"Holidays\" exported as holidays.json.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task Export_Cancelled_WritesNothingAndSaysNothing()
    {
        FakeFilePicker picker = new();
        using TempApp app = new(picker.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);

        await page.Cards[0].ExportCommand.ExecuteAsync(null);

        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    /// <summary>
    /// Any list file comes in as a catalog — its ticks dropped — and lands among the catalogs, never
    /// among the lists.
    /// </summary>
    [Fact]
    public async Task Import_OfATickedListFile_GivesACatalogWithNothingTicked()
    {
        FakeFilePicker picker = new();
        picker.ToOpen.Add(new InMemoryFile("liste-judith.json", Encoding.UTF8.GetBytes(TestLists.ReadJudithJson())));
        using TempApp app = new(picker.Register);
        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();

        await page.ImportCommand.ExecuteAsync(null);

        CatalogCardViewModel card = Assert.Single(page.Cards);
        Assert.Equal("Liste Judith", card.Name);
        Assert.Equal("94 items", card.ItemCountText);
        Assert.Equal(new ListProgress(0, 94), ListProgress.Of(card.Entry.List));
        Assert.Equal(new ListProgress(0, 94), ListProgress.Of((await app.StoredAsync(ListKind.Catalog, card.Entry.Id))!));
        Assert.Empty(app.Get<IActiveListService>().Entries);
        Assert.Equal("\"Liste Judith\" imported as a catalog.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task Import_Cancelled_AddsNothingAndSaysNothing()
    {
        FakeFilePicker picker = new();
        using TempApp app = new(picker.Register);
        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();

        await page.ImportCommand.ExecuteAsync(null);

        Assert.Empty(page.Cards);
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    /// <summary>
    /// The other half of the file-format claim: an exported catalog is a list file, and the Lists
    /// page imports it as a list.
    /// </summary>
    [Fact]
    public async Task AnExportedCatalog_ImportsOnTheListsPageAsAList()
    {
        FakeFilePicker picker = new() { SaveTarget = new InMemoryFile("holidays.json") };
        using TempApp app = new(picker.Register);
        CatalogsPageViewModel page = await LoadAsync(app, Holidays);
        await page.Cards[0].ExportCommand.ExecuteAsync(null);
        picker.ToOpen.Add(new InMemoryFile("holidays.json", picker.SaveTarget.Content));

        await app.Get<ListsPageViewModel>().ImportCommand.ExecuteAsync(null);

        WorkspaceEntry list = Assert.Single(app.Get<IActiveListService>().Entries);
        Assert.Equal("Holidays", list.List.Name);
        Assert.Equal(["Holidays"], await app.StoredNamesAsync(ListKind.List));
        Assert.Equal(new ListProgress(0, 3), ListProgress.Of(list.List));
    }

    [Fact]
    public async Task Share_AsksForAName_AndBothCardsSaySo()
    {
        (TempApp anna, TempApp bob) = await StartSharedAsync();
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        CatalogCardViewModel card = Assert.Single(anna.Get<CatalogsPageViewModel>().Cards);
        DialogService dialog = anna.Get<DialogService>();
        Assert.Equal((true, false, "", false, "Delete"), Sharing(card));

        Task cancelled = card.ShareCommand.ExecuteAsync(null);
        Assert.Equal(("Share \"Holidays\" with", true), (dialog.Title, dialog.IsPrompt));
        dialog.CancelCommand.Execute(null);
        await cancelled;
        Assert.False(card.HasSharingText);
        Assert.False(anna.Get<NotificationService>().IsVisible);

        await ShareAsync(anna, card, " bob ");
        Assert.Equal((true, true, "Shared with Bob", true, "Delete"), Sharing(card));
        Assert.Equal("\"Holidays\" is now shared with Bob.", anna.Get<NotificationService>().Message);

        CatalogsPageViewModel theirs = bob.Get<CatalogsPageViewModel>();
        Assert.Empty(theirs.Cards);
        await theirs.RefreshCommand.ExecuteAsync(null);
        Assert.Equal((false, false, "Shared by Anna", true, "Leave"), Sharing(Assert.Single(theirs.Cards)));
        Assert.Empty(await bob.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task Share_WithANameNobodyHas_OrWhenTheServerFails_SaysWhy_AndSharesNothing()
    {
        (TempApp anna, TempApp bob) = await StartSharedAsync();
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        CatalogCardViewModel card = Assert.Single(anna.Get<CatalogsPageViewModel>().Cards);

        await ShareAsync(anna, card, "Ana");
        Assert.StartsWith("Nobody called \"Ana\" uses this database yet.", anna.Get<NotificationService>().Message, StringComparison.Ordinal);
        Assert.False(card.HasSharingText);

        anna.RemoteRepository.Failure = "The server could not be reached.";
        await ShareAsync(anna, card, "Bob");
        Assert.Equal("The server could not be reached.", anna.Get<NotificationService>().Message);
        Assert.False(card.HasSharingText);
    }

    [Fact]
    public async Task StopSharing_AsksFirst_ThenTakesTheCatalogBack()
    {
        (TempApp anna, TempApp bob) = await StartSharedAsync();
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        CatalogCardViewModel card = Assert.Single(anna.Get<CatalogsPageViewModel>().Cards);
        DialogService dialog = anna.Get<DialogService>();
        await ShareAsync(anna, card, "Bob");

        Task declined = card.StopSharingCommand.ExecuteAsync(null);
        Assert.Equal(
            ("Stop sharing \"Holidays\"?", "Bob will no longer see it. It stays with you.", true),
            (dialog.Title, dialog.Message, dialog.IsDestructive));
        dialog.CancelCommand.Execute(null);
        await declined;
        Assert.True(card.CanStopSharing);

        Task confirmed = card.StopSharingCommand.ExecuteAsync(null);
        dialog.ConfirmCommand.Execute(null);
        await confirmed;

        Assert.Equal((true, false, "", false, "Delete"), Sharing(card));
        Assert.Empty(await bob.StoredNamesAsync(ListKind.Catalog));
        Assert.Equal(["Holidays"], await anna.StoredNamesAsync(ListKind.Catalog));
    }

    [Fact]
    public async Task Leave_AsksItsOwnQuestion_AndTheOwnerKeepsTheCatalog()
    {
        (TempApp anna, TempApp bob) = await StartSharedAsync();
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        await ShareAsync(anna, Assert.Single(anna.Get<CatalogsPageViewModel>().Cards), "Bob");
        CatalogsPageViewModel page = bob.Get<CatalogsPageViewModel>();
        await page.RefreshCommand.ExecuteAsync(null);
        DialogService dialog = bob.Get<DialogService>();

        Task leaving = Assert.Single(page.Cards).DeleteCommand.ExecuteAsync(null);
        Assert.Equal(
            ("Leave \"Holidays\"?", "You will no longer see it. It stays with Anna, who shared it.", true),
            (dialog.Title, dialog.Message, dialog.IsDestructive));
        dialog.ConfirmCommand.Execute(null);
        await leaving;

        Assert.Empty(page.Cards);
        Assert.Equal("You left \"Holidays\".", bob.Get<NotificationService>().Message);
        Assert.Equal(["Holidays"], await anna.StoredNamesAsync(ListKind.Catalog));

        // The owner's card follows at the next refresh.
        CatalogsPageViewModel owners = anna.Get<CatalogsPageViewModel>();
        await owners.RefreshCommand.ExecuteAsync(null);
        Assert.False(Assert.Single(owners.Cards).HasSharingText);
    }

    /// <summary>
    /// Starts the application on two people's phones, over the same remote database, where Anna has one catalog.
    /// </summary>
    private static async Task<(TempApp Anna, TempApp Bob)> StartSharedAsync()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        await anna.Get<ICatalogActions>().CreateAsync("Holidays", TestContext.Current.CancellationToken);

        return (anna, bob);
    }

    private static Task ShareAsync(TempApp app, CatalogCardViewModel card, string name)
    {
        DialogService dialog = app.Get<DialogService>();
        Task running = card.ShareCommand.ExecuteAsync(null);
        dialog.InputText = name;
        dialog.ConfirmCommand.Execute(null);

        return running;
    }

    private static (bool IsOwner, bool CanStopSharing, string Text, bool HasText, string DeleteLabel) Sharing(CatalogCardViewModel card)
        => (card.IsOwner, card.CanStopSharing, card.SharingText, card.HasSharingText, card.DeleteLabel);

    internal static async Task<CatalogsPageViewModel> LoadAsync(TempApp app, params string[] catalogs)
    {
        foreach (string json in catalogs)
        {
            app.AddCatalog(json);
        }

        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();
        await app.Get<IActiveCatalogService>().ReloadAsync(TestContext.Current.CancellationToken);

        return page;
    }

    private static List<ShellPage> Pushed(TempApp app)
        => ((RecordingNavigation)app.Get<INavigationService>()).Pushed;
}
