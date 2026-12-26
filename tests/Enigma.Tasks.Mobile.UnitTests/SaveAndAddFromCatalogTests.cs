using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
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
/// A list saved as a catalog, and items picked in a catalog added to a list that already exists —
/// the items it holds locked, the rest merged by category.
/// </summary>
public sealed class SaveAndAddFromCatalogTests
{
    private const string Rome = """
        {
          "schemaVersion": 1,
          "name": "Rome",
          "categories": [
            { "name": "clothes", "items": [ { "text": "SOCKS", "done": true }, { "text": "Hat" } ] }
          ]
        }
        """;

    /* ---------------------------------------------------------- save as catalog */

    [Fact]
    public async Task SaveAsCatalog_CopiesTheListUnticked_AndTheListKeepsItsTicks()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);
        WorkspaceEntry list = page.Cards[0].Entry;

        await Assert.IsType<ListCardViewModel>(page.Cards[0]).SaveAsCatalogCommand.ExecuteAsync(null);

        WorkspaceEntry catalog = Assert.Single(app.Get<IActiveCatalogService>().Entries);
        Assert.Equal("Liste Judith", catalog.List.Name);
        Assert.Equal(["Liste Judith"], await app.StoredNamesAsync(ListKind.Catalog));
        Assert.Equal(new ListProgress(0, 94), ListProgress.Of(catalog.List));
        Assert.Equal(
            list.List.Categories.Select(category => category.Name),
            catalog.List.Categories.Select(category => category.Name));
        Assert.Equal(
            list.List.Categories.SelectMany(category => category.Items).Select(item => item.Text),
            catalog.List.Categories.SelectMany(category => category.Items).Select(item => item.Text));
        Assert.Equal(new ListProgress(80, 94), ListProgress.Of(list.List));
        Assert.Single(app.Get<IActiveListService>().Entries);
        Assert.Equal("Catalog \"Liste Judith\" created.", app.Get<NotificationService>().Message);
        Assert.Equal("Liste Judith", Assert.Single(app.Get<CatalogsPageViewModel>().Cards).Name);
        Assert.Empty(((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public async Task SaveAsCatalog_WhenTheCatalogCannotBeWritten_SaysWhyAndAddsNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ListsPageViewModel page = await LoadJudithAsync(app);
        app.BreakDatabase();

        await Assert.IsType<ListCardViewModel>(page.Cards[0]).SaveAsCatalogCommand.ExecuteAsync(null);

        Assert.Empty(app.Get<IActiveCatalogService>().Entries);
        Assert.StartsWith("The catalog could not be created: ", app.Get<NotificationService>().Message, System.StringComparison.Ordinal);
        Assert.Equal(new ListProgress(80, 94), ListProgress.Of(page.Cards[0].Entry.List));
    }

    /* ------------------------------------------------------- add from a catalog */

    [Fact]
    public async Task AddFromCatalog_StartsAnAddSessionForTheOpenList()
    {
        using TempApp app = new(RecordingNavigation.Register);
        WorkspaceEntry rome = await OpenRomeAsync(app);

        await app.Get<ChecklistPageViewModel>().AddFromCatalogCommand.ExecuteAsync(null);

        IPickSession session = app.Get<IPickSession>();
        Assert.Equal(PickMode.AddToList, session.Mode);
        Assert.Same(rome, session.Target);
        Assert.Equal([ShellPage.Checklist, ShellPage.ChooseCatalog], ((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public async Task Picker_InAddMode_LocksTheItemsTheListHolds_AndCountsOnlyTheRest()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickToAddAsync(app);

        Assert.Equal("Add to Rome", picker.Title);
        Assert.Equal("from Holidays", picker.Subtitle);
        Assert.False(picker.ShowsName);
        Assert.Equal("Add", picker.ConfirmText);

        PickCategoryViewModel clothes = picker.Categories[1];
        PickItemViewModel socks = clothes.Items[0];
        Assert.True(socks.IsPresent);
        Assert.True(socks.IsSelected);
        Assert.False(socks.IsSelectable);
        Assert.False(clothes.Items[1].IsPresent);
        Assert.Equal("0 / 1", clothes.CountText);
        Assert.False(clothes.AllSelected);
        Assert.Equal(0, picker.SelectedCount);
        Assert.False(picker.ConfirmCommand.CanExecute(null));

        socks.IsSelected = false;
        Assert.True(socks.IsSelected);

        clothes.ToggleAllCommand.Execute(null);
        Assert.True(clothes.AllSelected);
        Assert.Equal("1 / 1", clothes.CountText);
        Assert.Equal(1, picker.SelectedCount);
        Assert.True(picker.ConfirmCommand.CanExecute(null));

        clothes.ToggleAllCommand.Execute(null);
        Assert.True(socks.IsSelected);
        Assert.False(clothes.Items[1].IsSelected);
    }

    [Fact]
    public async Task Picker_InAddMode_ACardWhoseItemsAreAllInTheList_HasNothingToPick()
    {
        using TempApp app = new(RecordingNavigation.Register);
        WorkspaceEntry rome = await OpenRomeAsync(app);
        app.Get<IListEditor>().AddItem(rome.List.Categories[0], "Shirts");
        PickItemsPageViewModel picker = await PickToAddAsync(app, alreadyOpen: true);

        PickCategoryViewModel clothes = picker.Categories[1];

        Assert.False(clothes.HasSelectable);
        Assert.True(clothes.AllSelected);
        Assert.Equal("0 / 0", clothes.CountText);
        Assert.True(picker.Categories[0].HasSelectable);
    }

    /// <summary>
    /// Add merges each item into the list's category of the same name — case aside — or
    /// a new category at the end, unticked, saves, goes back to the Checklist page past the chooser
    /// and the picker, and says how many went in.
    /// </summary>
    [Fact]
    public async Task Add_MergesThePickedItems_SavesThem_GoesBack_AndSaysHowMany()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickToAddAsync(app);
        WorkspaceEntry rome = app.Get<IPickSession>().Target!;
        picker.Categories[1].Items[1].IsSelected = true;
        picker.Categories[0].Items[0].IsSelected = true;

        await picker.ConfirmCommand.ExecuteAsync(null);

        Assert.Equal(["clothes", "Papers"], rome.List.Categories.Select(category => category.Name));
        Assert.Equal(["SOCKS", "Hat", "Shirts"], rome.List.Categories[0].Items.Select(item => item.Text));
        Assert.Equal(["Passport"], rome.List.Categories[1].Items.Select(item => item.Text));
        Assert.Equal(new ListProgress(1, 4), ListProgress.Of(rome.List));
        Assert.Equal(2, ((RecordingNavigation)app.Get<INavigationService>()).Backs);
        Assert.Equal("2 items added.", app.Get<NotificationService>().Message);

        ChecklistPageViewModel checklist = app.Get<ChecklistPageViewModel>();
        Assert.Equal(["Shirts"], checklist.Categories[0].Items.Skip(2).Select(row => row.Text));
        Assert.Equal("1 / 4", checklist.ProgressText);

        IActiveListService lists = app.Get<IActiveListService>();
        await lists.FlushAsync(TestContext.Current.CancellationToken);
        TaskList saved = (await app.StoredAsync(ListKind.List, rome.Id))!;
        Assert.Equal(["SOCKS", "Hat", "Shirts", "Passport"], saved.Categories.SelectMany(category => category.Items).Select(item => item.Text));
    }

    [Fact]
    public async Task Add_OfOneItem_SaysSoInTheSingular()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickToAddAsync(app);
        picker.Categories[0].Items[0].IsSelected = true;

        await picker.ConfirmCommand.ExecuteAsync(null);

        Assert.Equal("1 item added.", app.Get<NotificationService>().Message);
    }

    /* ----------------------------------------------------------------- helpers */

    private static async Task<ListsPageViewModel> LoadJudithAsync(TempApp app)
    {
        app.AddList(TestLists.ReadJudithJson());
        ListsPageViewModel page = app.Get<ListsPageViewModel>();
        await app.Get<IActiveListService>().ReloadAsync(TestContext.Current.CancellationToken);
        await app.Get<IActiveCatalogService>().ReloadAsync(TestContext.Current.CancellationToken);

        return page;
    }

    private static async Task<WorkspaceEntry> OpenRomeAsync(TempApp app)
    {
        app.AddList(Rome);
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);
        ListsPageViewModel lists = app.Get<ListsPageViewModel>();
        app.Get<ChecklistPageViewModel>();
        await app.Get<IActiveListService>().ReloadAsync(TestContext.Current.CancellationToken);
        await app.Get<IActiveCatalogService>().ReloadAsync(TestContext.Current.CancellationToken);
        await lists.Cards[0].OpenCommand.ExecuteAsync(null);

        return app.Get<IActiveListService>().Current!;
    }

    private static async Task<PickItemsPageViewModel> PickToAddAsync(TempApp app, bool alreadyOpen = false)
    {
        if (!alreadyOpen)
        {
            await OpenRomeAsync(app);
        }

        ChooseCatalogPageViewModel chooser = app.Get<ChooseCatalogPageViewModel>();
        PickItemsPageViewModel picker = app.Get<PickItemsPageViewModel>();
        await app.Get<ChecklistPageViewModel>().AddFromCatalogCommand.ExecuteAsync(null);
        await chooser.Cards[0].ChooseCommand.ExecuteAsync(null);

        return picker;
    }
}
