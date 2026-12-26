using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The catalog editor: always in the editing layout, every edit the list edit mode offers bar
/// ticking, Undo, folding remembered per catalog, and every change written to the catalog's file.
/// </summary>
public sealed class CatalogPageViewModelTests
{
    [Fact]
    public async Task Opening_ShowsTheCatalogsCategoriesInTheEditingLayout()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);

        Assert.Equal("Holidays", page.Title);
        Assert.True(page.IsEditing);
        Assert.True(page.HasCategories);
        Assert.Equal(["Papers", "Clothes"], page.Categories.Select(card => card.Name));
        Assert.Equal([1, 2], page.Categories.Select(card => card.ItemCount));
        Assert.Equal(["Socks", "Shirts"], page.Categories[1].Items.Select(row => row.Text));
    }

    [Fact]
    public async Task AnEmptyCatalog_ShowsTheEmptyState()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogsPageViewModel catalogs = await CatalogsPageViewModelTests.LoadAsync(
            app,
            """{ "schemaVersion": 1, "name": "Vide", "categories": [] }""");
        await catalogs.Cards[0].OpenCommand.ExecuteAsync(null);

        CatalogPageViewModel page = app.Get<CatalogPageViewModel>();

        Assert.True(page.IsEmpty);
        Assert.False(page.HasCategories);
    }

    [Fact]
    public async Task AddCategory_AsksForANameAndAppendsIt_AndCancelAddsNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task cancelled = page.AddCategoryCommand.ExecuteAsync(null);
        dialog.CancelCommand.Execute(null);
        await cancelled;
        Assert.Equal(2, page.Categories.Count);

        Task running = page.AddCategoryCommand.ExecuteAsync(null);
        dialog.InputText = "Beach";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal(["Papers", "Clothes", "Beach"], page.Categories.Select(card => card.Name));
    }

    [Fact]
    public async Task AddItem_AppendsAnUntickedItem()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        CategoryCardViewModel clothes = page.Categories[1];

        await AddItemAsync(app, clothes, "Jumper");

        Assert.Equal(["Socks", "Shirts", "Jumper"], clothes.Items.Select(row => row.Text));
        Assert.False(clothes.Items[^1].Item.Done);
        Assert.Equal(3, clothes.ItemCount);
    }

    [Fact]
    public async Task RenamingAndMovingItemsAndCategories_ChangeTheCatalog()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task renaming = page.Categories[1].Items[0].RenameCommand.ExecuteAsync(null);
        Assert.Equal("Socks", dialog.InputText);
        dialog.InputText = "Warm socks";
        dialog.ConfirmCommand.Execute(null);
        await renaming;

        page.Categories[1].Items[1].MoveUpCommand.Execute(null);
        page.Categories[1].MoveUpCommand.Execute(null);

        Assert.Equal(["Clothes", "Papers"], page.Categories.Select(card => card.Name));
        Assert.Equal(["Shirts", "Warm socks"], page.Categories[0].Items.Select(row => row.Text));
    }

    [Fact]
    public async Task DeletingAnItem_OffersUndo_AndUndoPutsItBack()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        NotificationService notifications = app.Get<NotificationService>();

        page.Categories[1].Items[0].DeleteCommand.Execute(null);

        Assert.Equal(["Shirts"], page.Categories[1].Items.Select(row => row.Text));
        Assert.Equal("\"Socks\" deleted.", notifications.Message);
        Assert.Equal("Undo", notifications.ActionText);

        notifications.ActionCommand.Execute(null);

        Assert.Equal(["Socks", "Shirts"], page.Categories[1].Items.Select(row => row.Text));
    }

    [Fact]
    public async Task DeletingACategoryWithItems_AsksFirst()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task declined = page.Categories[1].DeleteCommand.ExecuteAsync(null);
        Assert.True(dialog.IsDestructive);
        dialog.CancelCommand.Execute(null);
        await declined;
        Assert.Equal(2, page.Categories.Count);

        Task confirmed = page.Categories[1].DeleteCommand.ExecuteAsync(null);
        dialog.ConfirmCommand.Execute(null);
        await confirmed;

        Assert.Equal(["Papers"], page.Categories.Select(card => card.Name));
    }

    [Fact]
    public async Task RenameCatalog_RenamesTheTitleAndTheFile_AndCancelChangesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task cancelled = page.RenameCatalogCommand.ExecuteAsync(null);
        dialog.CancelCommand.Execute(null);
        await cancelled;
        Assert.Equal("Holidays", page.Title);

        Task running = page.RenameCatalogCommand.ExecuteAsync(null);
        Assert.Equal("Rename the catalog", dialog.Title);
        Assert.Equal("Holidays", dialog.InputText);
        dialog.InputText = "Summer";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal("Summer", page.Title);
        Assert.Equal(["Summer"], await app.StoredNamesAsync(ListKind.Catalog));
    }

    [Fact]
    public async Task Export_WritesTheOpenCatalog()
    {
        FakeFilePicker picker = new() { SaveTarget = new InMemoryFile("holidays.json") };
        using TempApp app = new(picker.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);

        await page.ExportCommand.ExecuteAsync(null);

        Assert.Equal("holidays.json", picker.SuggestedName);
        Assert.NotEmpty(picker.SaveTarget.Content);
    }

    /// <summary>
    /// A fold is remembered for the catalog it was made in.
    /// </summary>
    [Fact]
    public async Task Folding_IsRememberedPerCatalog()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        CategoryCardViewModel clothes = page.Categories[1];

        clothes.ToggleCollapsedCommand.Execute(null);

        AppSettings settings = app.Get<ISettingsService>().Current;
        Assert.True(clothes.IsCollapsed);
        Assert.Equal([clothes.Category.Id], settings.CollapsedIn(app.Get<IActiveCatalogService>().Current!.Id));

        IActiveCatalogService catalogs = app.Get<IActiveCatalogService>();
        WorkspaceEntry entry = catalogs.Current!;
        catalogs.Open(null);
        catalogs.Open(entry);

        Assert.True(page.Categories[1].IsCollapsed);
        Assert.False(page.Categories[0].IsCollapsed);
    }

    /// <summary>
    /// Every edit is a scheduled save to the catalog: after a flush, reading the database
    /// again — what a restart does — finds the edits, and there is still no list.
    /// </summary>
    [Fact]
    public async Task Edits_SurviveARestart()
    {
        using TempApp app = new(RecordingNavigation.Register);
        CatalogPageViewModel page = await OpenHolidaysAsync(app);
        await AddItemAsync(app, page.Categories[1], "Jumper");
        page.Categories[0].Items[0].DeleteCommand.Execute(null);
        IActiveCatalogService catalogs = app.Get<IActiveCatalogService>();

        await catalogs.FlushAsync(TestContext.Current.CancellationToken);
        await catalogs.ReloadAsync(TestContext.Current.CancellationToken);

        TaskList reread = Assert.Single(catalogs.Entries).List;
        Assert.Empty(reread.Categories[0].Items);
        Assert.Equal(["Socks", "Shirts", "Jumper"], reread.Categories[1].Items.Select(item => item.Text));
        Assert.Empty(await app.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task EditingACatalog_LeavesTheOpenListAlone()
    {
        using TempApp app = new(RecordingNavigation.Register);
        app.AddList(TestLists.ReadJudithJson());
        IActiveListService lists = app.Get<IActiveListService>();
        await lists.ReloadAsync(TestContext.Current.CancellationToken);
        lists.Open(lists.Entries[0]);
        int before = ListProgress.Of(lists.Current!.List).Total;
        int checklistCategories = app.Get<ChecklistPageViewModel>().Categories.Count;
        CatalogPageViewModel page = await OpenHolidaysAsync(app);

        await AddItemAsync(app, page.Categories[1], "Jumper");

        Assert.Equal(before, ListProgress.Of(lists.Current!.List).Total);
        Assert.Equal(checklistCategories, app.Get<ChecklistPageViewModel>().Categories.Count);
        Assert.False(app.Get<IListEditor>().CanUndo);
    }

    private static async Task AddItemAsync(TempApp app, CategoryCardViewModel category, string name)
    {
        DialogService dialog = app.Get<DialogService>();
        Task adding = category.AddItemCommand.ExecuteAsync(null);
        dialog.InputText = name;
        dialog.ConfirmCommand.Execute(null);
        await adding;
    }

    private static async Task<CatalogPageViewModel> OpenHolidaysAsync(TempApp app)
    {
        CatalogsPageViewModel catalogs = await CatalogsPageViewModelTests.LoadAsync(app, CatalogsPageViewModelTests.Holidays);
        CatalogPageViewModel page = app.Get<CatalogPageViewModel>();
        await catalogs.Cards[0].OpenCommand.ExecuteAsync(null);

        return page;
    }
}
