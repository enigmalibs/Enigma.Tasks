using System.Collections.Generic;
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
/// Lists → + → From a catalog… → choose a catalog → pick items → name → Create: the chooser, the
/// picker's selection rules, and the list that comes out of it.
/// </summary>
public sealed class NewListFromCatalogTests
{
    private const string Trip = """
        {
          "schemaVersion": 1,
          "name": "Trip",
          "categories": [
            { "name": "Papers", "items": [ { "text": "Passport" }, { "text": "Tickets" } ] },
            { "name": "Beach", "items": [] },
            { "name": "Clothes", "items": [ { "text": "Socks" }, { "text": "Shirts" }, { "text": "Hat" } ] }
          ]
        }
        """;

    [Fact]
    public async Task NewListFromCatalog_StartsANewListSessionOnTheChooser()
    {
        using TempApp app = new(RecordingNavigation.Register);

        await app.Get<ListsPageViewModel>().NewListFromCatalogCommand.ExecuteAsync(null);

        Assert.Equal(PickMode.NewList, app.Get<IPickSession>().Mode);
        Assert.Null(app.Get<IPickSession>().Catalog);
        Assert.Equal([ShellPage.ChooseCatalog], Navigation(app).Pushed);
    }

    [Fact]
    public async Task Chooser_WithNoCatalog_OffersTheCatalogsPage()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChooseCatalogPageViewModel chooser = app.Get<ChooseCatalogPageViewModel>();

        Assert.True(chooser.IsEmpty);
        await chooser.OpenCatalogsCommand.ExecuteAsync(null);

        Assert.Equal([ShellPage.Catalogs], Navigation(app).Pushed);
    }

    [Fact]
    public async Task Chooser_ShowsTheCatalogs_AndATapOpensThePickerForThatOne()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChooseCatalogPageViewModel chooser = await LoadAsync(app);

        Assert.False(chooser.IsEmpty);
        Assert.Equal(["Holidays", "Trip"], chooser.Cards.Select(card => card.Name));
        Assert.Equal("5 items", chooser.Cards[1].ItemCountText);

        await chooser.Cards[1].ChooseCommand.ExecuteAsync(null);

        Assert.Same(chooser.Cards[1].Entry, app.Get<IPickSession>().Catalog);
        Assert.Equal([ShellPage.PickItems], Navigation(app).Pushed);
    }

    /// <summary>
    /// Two people each have a catalog of the same name, and one of them shares it with the other.
    /// </summary>
    [Fact]
    public async Task Chooser_SaysWhoSharedACatalog_AndNothingOfOnesOwn()
    {
        (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync(RecordingNavigation.Register);
        using TempApp annaScope = anna;
        using TempApp bobScope = bob;
        WorkspaceEntry hers = (await anna.Get<ICatalogActions>().CreateAsync("Holidays", TestContext.Current.CancellationToken))!;
        await anna.Get<ICatalogActions>().ShareAsync(hers, "Bob", TestContext.Current.CancellationToken);
        WorkspaceEntry own = (await bob.Get<ICatalogActions>().CreateAsync("Holidays", TestContext.Current.CancellationToken))!;
        await bob.Get<IActiveCatalogService>().RefreshAsync(TestContext.Current.CancellationToken);

        ChooseCatalogPageViewModel chooser = bob.Get<ChooseCatalogPageViewModel>();

        Assert.Equal(("Shared by Anna", true), SharedBy(hers));
        Assert.Equal(("", false), SharedBy(own));

        (string Text, bool HasText) SharedBy(WorkspaceEntry catalog)
        {
            CatalogChoiceViewModel card = chooser.Cards.Single(choice => choice.Entry.Id == catalog.Id);

            return (card.SharedByText, card.HasSharedByText);
        }
    }

    [Fact]
    public async Task Picker_StartsWithNothingPicked_TheNamePrefilled_AndEmptyCategoriesHidden()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);

        Assert.Equal("New list", picker.Title);
        Assert.Equal("from Trip", picker.Subtitle);
        Assert.Equal("Trip", picker.Name);
        Assert.Equal("Create", picker.ConfirmText);
        Assert.Equal(["Papers", "Clothes"], picker.Categories.Select(card => card.Name));
        Assert.All(picker.Categories.SelectMany(card => card.Items), row => Assert.False(row.IsSelected), throwIfEmpty: true);
        Assert.Equal(["0 / 2", "0 / 3"], picker.Categories.Select(card => card.CountText));
        Assert.All(picker.Categories, card => Assert.False(card.AllSelected), throwIfEmpty: true);
        Assert.Equal(0, picker.SelectedCount);
        Assert.False(picker.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public async Task PickingOneItem_EnablesCreate_AndShowsTheCardInBetween()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);
        PickCategoryViewModel clothes = picker.Categories[1];

        clothes.Items[1].IsSelected = true;

        Assert.Equal("1 / 3", clothes.CountText);
        Assert.Null(clothes.AllSelected);
        Assert.Equal(1, picker.SelectedCount);
        Assert.True(picker.ConfirmCommand.CanExecute(null));

        clothes.Items[1].IsSelected = false;

        Assert.False(clothes.AllSelected);
        Assert.False(picker.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public async Task SelectAll_PicksEveryItem_ThenNone_AndFromInBetweenPicksEveryItem()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);
        PickCategoryViewModel clothes = picker.Categories[1];
        List<string?> changes = [];
        clothes.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        clothes.ToggleAllCommand.Execute(null);
        Assert.True(clothes.AllSelected);
        Assert.Equal("3 / 3", clothes.CountText);
        Assert.Equal(3, picker.SelectedCount);
        Assert.Contains(nameof(PickCategoryViewModel.AllSelected), changes);

        clothes.ToggleAllCommand.Execute(null);
        Assert.False(clothes.AllSelected);
        Assert.Equal(0, picker.SelectedCount);

        clothes.Items[0].IsSelected = true;
        clothes.ToggleAllCommand.Execute(null);
        Assert.True(clothes.AllSelected);
        Assert.All(clothes.Items, row => Assert.True(row.IsSelected), throwIfEmpty: true);
        Assert.Equal("0 / 2", picker.Categories[0].CountText);
    }

    [Fact]
    public async Task Create_WritesExactlyThePickedItems_InCatalogOrder_Unticked_AndOpensTheList()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);
        TaskList catalog = app.Get<IPickSession>().Catalog!.List;
        picker.Categories[1].Items[2].IsSelected = true;
        picker.Categories[0].Items[0].IsSelected = true;
        picker.Categories[1].Items[0].IsSelected = true;
        picker.Name = "Rome";

        await picker.ConfirmCommand.ExecuteAsync(null);

        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry entry = Assert.Single(lists.Entries);
        Assert.Same(entry, lists.Current);
        Assert.Equal("Rome", entry.List.Name);
        Assert.Equal(["Rome"], await app.StoredNamesAsync(ListKind.List));
        Assert.Equal(["Papers", "Clothes"], entry.List.Categories.Select(category => category.Name));
        Assert.Equal(["Passport"], entry.List.Categories[0].Items.Select(item => item.Text));
        Assert.Equal(["Socks", "Hat"], entry.List.Categories[1].Items.Select(item => item.Text));
        Assert.Equal(new ListProgress(0, 3), ListProgress.Of(entry.List));
        Assert.Empty(Ids(entry.List).Intersect(Ids(catalog)));
        Assert.Equal([ShellPage.Checklist], Navigation(app).Resets);
        Assert.Equal("Rome", app.Get<ChecklistPageViewModel>().Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithABlankName_NamesTheListAfterTheCatalog(string name)
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);
        picker.Categories[0].Items[0].IsSelected = true;
        picker.Name = name;

        await picker.ConfirmCommand.ExecuteAsync(null);

        Assert.Equal("Trip", Assert.Single(app.Get<IActiveListService>().Entries).List.Name);
    }

    [Fact]
    public async Task ChoosingAgain_StartsThePickerAfresh()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);
        picker.Categories[0].Items[0].IsSelected = true;
        picker.Name = "Rome";
        ChooseCatalogPageViewModel chooser = app.Get<ChooseCatalogPageViewModel>();

        await chooser.Cards[0].ChooseCommand.ExecuteAsync(null);

        Assert.Equal("Holidays", picker.Name);
        Assert.Equal("from Holidays", picker.Subtitle);
        Assert.Equal(0, picker.SelectedCount);
        Assert.False(picker.ConfirmCommand.CanExecute(null));
    }

    /// <summary>
    /// A list built from a catalog is a snapshot: editing the catalog afterwards leaves it alone.
    /// </summary>
    [Fact]
    public async Task EditingTheCatalogAfterwards_DoesNotChangeTheList()
    {
        using TempApp app = new(RecordingNavigation.Register);
        PickItemsPageViewModel picker = await PickFromTripAsync(app);
        WorkspaceEntry catalog = app.Get<IPickSession>().Catalog!;
        picker.Categories[1].Items[0].IsSelected = true;
        await picker.ConfirmCommand.ExecuteAsync(null);
        WorkspaceEntry list = app.Get<IActiveListService>().Entries.Single();
        IActiveCatalogService catalogs = app.Get<IActiveCatalogService>();
        ICatalogEditor editor = app.Get<ICatalogEditor>();

        catalogs.Open(catalog);
        editor.RenameItem(catalog.List.Categories[2].Items[0], "Wool socks");
        editor.AddItem(catalog.List.Categories[2], "Scarf");
        await catalogs.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Socks"], list.List.Categories.Single().Items.Select(item => item.Text));
    }

    private static async Task<ChooseCatalogPageViewModel> LoadAsync(TempApp app)
    {
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);
        app.AddCatalog(Trip);
        ChooseCatalogPageViewModel chooser = app.Get<ChooseCatalogPageViewModel>();
        await app.Get<IActiveCatalogService>().ReloadAsync(TestContext.Current.CancellationToken);

        return chooser;
    }

    private static async Task<PickItemsPageViewModel> PickFromTripAsync(TempApp app)
    {
        ChooseCatalogPageViewModel chooser = await LoadAsync(app);
        PickItemsPageViewModel picker = app.Get<PickItemsPageViewModel>();
        await app.Get<IPickSession>().StartNewListAsync();
        await chooser.Cards.Single(card => card.Name == "Trip").ChooseCommand.ExecuteAsync(null);

        return picker;
    }

    private static IEnumerable<string> Ids(TaskList list)
        => list.Categories.Select(category => category.Id)
            .Concat(list.Categories.SelectMany(category => category.Items).Select(item => item.Id));

    private static RecordingNavigation Navigation(TempApp app) => (RecordingNavigation)app.Get<INavigationService>();
}
