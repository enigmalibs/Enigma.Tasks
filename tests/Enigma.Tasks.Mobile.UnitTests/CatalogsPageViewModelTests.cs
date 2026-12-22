using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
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
