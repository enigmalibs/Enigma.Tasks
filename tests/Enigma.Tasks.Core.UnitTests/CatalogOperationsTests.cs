using System.Collections.Generic;
using System.Linq;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The pick rules between lists and catalogs: saving a list as a catalog, building a list from
/// picked catalog items, and adding picked items to an existing list.
/// </summary>
public sealed class CatalogOperationsTests
{
    private readonly SequentialIdGenerator _ids = new();
    private readonly ListOperations _operations;
    private readonly CatalogOperations _catalogs;

    public CatalogOperationsTests()
    {
        _operations = new ListOperations(_ids);
        _catalogs = new CatalogOperations(_operations);
    }

    /* ---------------------------------------------------------------- ToCatalog */

    [Fact]
    public void ToCatalog_CopiesEverything_Unticked_WithFreshIds_AndLeavesTheListAlone()
    {
        TaskList list = TestLists.Sample(_ids);

        TaskList catalog = _catalogs.ToCatalog(list);

        Assert.Equal("Essai", catalog.Name);
        Assert.Equal(["Habits", "Dormir"], catalog.Categories.Select(category => category.Name));
        Assert.Equal(["Bodys", "Chaussettes", "Doudou"], Texts(catalog));
        Assert.Equal(new ListProgress(0, 3), ListProgress.Of(catalog));
        Assert.Empty(AllIds(catalog).Intersect(AllIds(list)));
        Assert.Equal(new ListProgress(1, 3), ListProgress.Of(list));
    }

    /* -------------------------------------------------------- CreateFromCatalog */

    [Fact]
    public void CreateFromCatalog_TakesThePickedItemsOnly_InCatalogOrder_Unticked_WithFreshIds()
    {
        TaskList catalog = Holidays();
        ListOperations.Toggle(catalog, Item(catalog, "Passport").Id, true);
        HashSet<string> picked = [Item(catalog, "Toothbrush").Id, Item(catalog, "Passport").Id, Item(catalog, "Shirts").Id];

        TaskList list = _catalogs.CreateFromCatalog(catalog, picked, "Rome");

        Assert.Equal("Rome", list.Name);
        Assert.Equal(["Papers", "Clothes", "Bathroom"], list.Categories.Select(category => category.Name));
        Assert.Equal(["Passport", "Shirts", "Toothbrush"], Texts(list));
        Assert.Equal(0, ListProgress.Of(list).Done);
        Assert.Empty(AllIds(list).Intersect(AllIds(catalog)));
    }

    [Fact]
    public void CreateFromCatalog_LeavesOutACategoryWithNothingPicked()
    {
        TaskList catalog = Holidays();

        TaskList list = _catalogs.CreateFromCatalog(catalog, new HashSet<string> { Item(catalog, "Socks").Id }, null);

        Assert.Equal(["Clothes"], list.Categories.Select(category => category.Name));
        Assert.Equal(["Socks"], Texts(list));
    }

    [Fact]
    public void CreateFromCatalog_WithNothingPicked_GivesAnEmptyList()
    {
        TaskList list = _catalogs.CreateFromCatalog(Holidays(), new HashSet<string>(), null);

        Assert.Equal("Holidays", list.Name);
        Assert.Empty(list.Categories);
    }

    [Fact]
    public void CreateFromCatalog_IgnoresIdsTheCatalogDoesNotHave_AndLeavesTheCatalogAlone()
    {
        TaskList catalog = Holidays();
        int before = ListProgress.Of(catalog).Total;

        TaskList list = _catalogs.CreateFromCatalog(catalog, new HashSet<string> { "i-unknown", Item(catalog, "Socks").Id }, null);

        Assert.Equal(["Socks"], Texts(list));
        Assert.Equal(before, ListProgress.Of(catalog).Total);
    }

    [Theory]
    [InlineData(null, "Holidays", "Holidays")]
    [InlineData("", "Holidays", "Holidays")]
    [InlineData("   ", "Holidays", "Holidays")]
    [InlineData("  Rome  ", "Holidays", "Rome")]
    [InlineData(null, "  ", ListSchema.DefaultListName)]
    public void CreateFromCatalog_NameFallsBackToTheCatalogsThenToTheDefault(string? name, string catalogName, string expected)
    {
        TaskList catalog = Holidays();
        catalog.Name = catalogName;

        TaskList list = _catalogs.CreateFromCatalog(catalog, new HashSet<string>(), name);

        Assert.Equal(expected, list.Name);
    }

    /* ---------------------------------------------------------- PresentItemIds */

    [Fact]
    public void PresentItemIds_MatchesCategoryAndText_TrimmedAndIgnoringCase()
    {
        TaskList catalog = Holidays();
        TaskList list = _operations.CreateList("Rome");
        TaskCategory clothes = _operations.AddCategory(list, "clothes");
        clothes.Name = "  clothes ";
        _operations.AddItem(list, clothes.Id, "SOCKS")!.Text = "  SOCKS  ";
        TaskCategory other = _operations.AddCategory(list, "Bathroom stuff");
        _operations.AddItem(list, other.Id, "Toothbrush");

        IReadOnlySet<string> present = CatalogOperations.PresentItemIds(list, catalog);

        Assert.Equal([Item(catalog, "Socks").Id], present);
    }

    [Fact]
    public void PresentItemIds_FindsAnItemInAnyCategoryOfTheSameName()
    {
        TaskList catalog = Holidays();
        TaskList list = _operations.CreateList("Rome");
        _operations.AddCategory(list, "Clothes");
        TaskCategory second = _operations.AddCategory(list, "Clothes");
        _operations.AddItem(list, second.Id, "Shirts");

        IReadOnlySet<string> present = CatalogOperations.PresentItemIds(list, catalog);

        Assert.Equal([Item(catalog, "Shirts").Id], present);
    }

    [Fact]
    public void PresentItemIds_OfAListWithNothingInCommon_IsEmpty()
    {
        Assert.Empty(CatalogOperations.PresentItemIds(TestLists.Sample(_ids), Holidays()));
    }

    /* ---------------------------------------------------------- AddFromCatalog */

    [Fact]
    public void AddFromCatalog_PutsItemsAtTheEndOfTheSameNamedCategory_Unticked_WithFreshIds()
    {
        TaskList catalog = Holidays();
        TaskList list = _operations.CreateList("Rome");
        TaskCategory clothes = _operations.AddCategory(list, "CLOTHES");
        clothes.Name = " CLOTHES ";
        _operations.AddItem(list, clothes.Id, "Hat");
        ListOperations.Toggle(list, clothes.Items[0].Id, true);
        string socksId = Item(catalog, "Socks").Id;

        int added = _catalogs.AddFromCatalog(list, catalog, new HashSet<string> { socksId });

        Assert.Equal(1, added);
        TaskCategory only = Assert.Single(list.Categories);
        Assert.Equal(["Hat", "Socks"], only.Items.Select(item => item.Text));
        Assert.False(only.Items[1].Done);
        Assert.NotEqual(socksId, only.Items[1].Id);
        Assert.True(only.Items[0].Done);
    }

    [Fact]
    public void AddFromCatalog_AppendsANewCategoryAtTheEnd_WhenTheListHasNone()
    {
        TaskList catalog = Holidays();
        TaskList list = TestLists.Sample(_ids);

        int added = _catalogs.AddFromCatalog(list, catalog, new HashSet<string> { Item(catalog, "Toothbrush").Id, Item(catalog, "Passport").Id });

        Assert.Equal(2, added);
        Assert.Equal(["Habits", "Dormir", "Papers", "Bathroom"], list.Categories.Select(category => category.Name));
        Assert.Equal(["Passport"], list.Categories[2].Items.Select(item => item.Text));
        Assert.Equal(["Toothbrush"], list.Categories[3].Items.Select(item => item.Text));
        Assert.Equal(new ListProgress(1, 5), ListProgress.Of(list));
    }

    [Fact]
    public void AddFromCatalog_SkipsItemsTheListAlreadyHolds()
    {
        TaskList catalog = Holidays();
        TaskList list = _operations.CreateList("Rome");
        TaskCategory clothes = _operations.AddCategory(list, "clothes");
        _operations.AddItem(list, clothes.Id, "socks")!.Text = " socks ";

        int added = _catalogs.AddFromCatalog(list, catalog, new HashSet<string> { Item(catalog, "Socks").Id, Item(catalog, "Shirts").Id });

        Assert.Equal(1, added);
        Assert.Equal([" socks ", "Shirts"], Assert.Single(list.Categories).Items.Select(item => item.Text));
    }

    [Fact]
    public void AddFromCatalog_IntoAListWithTwoSameNamedCategories_UsesTheFirst()
    {
        TaskList catalog = Holidays();
        TaskList list = _operations.CreateList("Rome");
        TaskCategory first = _operations.AddCategory(list, "Clothes");
        TaskCategory second = _operations.AddCategory(list, "Clothes");

        _catalogs.AddFromCatalog(list, catalog, new HashSet<string> { Item(catalog, "Socks").Id });

        Assert.Equal(["Socks"], first.Items.Select(item => item.Text));
        Assert.Empty(second.Items);
    }

    [Fact]
    public void AddFromCatalog_MergesTwoSameNamedCatalogCategoriesIntoOne_AndNeverAddsAnItemTwice()
    {
        TaskList catalog = Holidays();
        TaskCategory more = _operations.AddCategory(catalog, "clothes");
        TaskItem jumper = _operations.AddItem(catalog, more.Id, "Jumper")!;
        TaskItem socksAgain = _operations.AddItem(catalog, more.Id, "SOCKS")!;
        TaskList list = _operations.CreateList("Rome");

        int added = _catalogs.AddFromCatalog(list, catalog, new HashSet<string> { Item(catalog, "Socks").Id, jumper.Id, socksAgain.Id });

        Assert.Equal(2, added);
        TaskCategory only = Assert.Single(list.Categories);
        Assert.Equal("Clothes", only.Name);
        Assert.Equal(["Socks", "Jumper"], only.Items.Select(item => item.Text));
    }

    [Fact]
    public void AddFromCatalog_WithNothingPickedOrOnlyUnknownIds_ChangesNothing()
    {
        TaskList catalog = Holidays();
        TaskList list = TestLists.Sample(_ids);

        Assert.Equal(0, _catalogs.AddFromCatalog(list, catalog, new HashSet<string>()));
        Assert.Equal(0, _catalogs.AddFromCatalog(list, catalog, new HashSet<string> { "i-unknown" }));
        Assert.Equal(["Habits", "Dormir"], list.Categories.Select(category => category.Name));
        Assert.Equal(3, ListProgress.Of(list).Total);
    }

    /* ----------------------------------------------------------------- helpers */

    /// <summary>
    /// A catalog of four categories: Papers (Passport), Clothes (Socks, Shirts), Bathroom
    /// (Toothbrush) and an empty Beach.
    /// </summary>
    private TaskList Holidays()
    {
        TaskList catalog = _operations.CreateList("Holidays");
        TaskCategory papers = _operations.AddCategory(catalog, "Papers");
        TaskCategory clothes = _operations.AddCategory(catalog, "Clothes");
        TaskCategory bathroom = _operations.AddCategory(catalog, "Bathroom");
        _operations.AddCategory(catalog, "Beach");
        _operations.AddItem(catalog, papers.Id, "Passport");
        _operations.AddItem(catalog, clothes.Id, "Socks");
        _operations.AddItem(catalog, clothes.Id, "Shirts");
        _operations.AddItem(catalog, bathroom.Id, "Toothbrush");

        return catalog;
    }

    private static TaskItem Item(TaskList list, string text)
        => list.Categories.SelectMany(category => category.Items).First(item => item.Text == text);

    private static IEnumerable<string> Texts(TaskList list)
        => list.Categories.SelectMany(category => category.Items).Select(item => item.Text);

    private static IEnumerable<string> AllIds(TaskList list)
        => list.Categories.Select(category => category.Id)
            .Concat(list.Categories.SelectMany(category => category.Items).Select(item => item.Id));
}
