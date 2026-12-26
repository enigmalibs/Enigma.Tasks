using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
/// The order the user puts lists and catalogs in: what changes it, and what it survives.
/// </summary>
public sealed class ListOrderTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MoveUpAndDown_MoveAListByOne_AndStopAtTheEnds()
    {
        using TempApp app = await StartAsync("Apples", "Bread", "Cheese");
        ListsPageViewModel page = app.Get<ListsPageViewModel>();
        ListCardViewModel cheese = page.Cards[2];

        cheese.MoveUpCommand.Execute(null);
        Assert.Equal(["Apples", "Cheese", "Bread"], Names(app));
        Assert.Same(cheese, page.Cards[1]);

        cheese.MoveUpCommand.Execute(null);
        cheese.MoveUpCommand.Execute(null);
        Assert.Equal(["Cheese", "Apples", "Bread"], Names(app));

        page.Cards[2].MoveDownCommand.Execute(null);
        cheese.MoveDownCommand.Execute(null);
        Assert.Equal(["Apples", "Cheese", "Bread"], Names(app));
        Assert.Equal(Names(app), page.Cards.Select(card => card.Name));
    }

    [Theory]
    [InlineData(0, 0, false, "Apples Bread Cheese")]
    [InlineData(0, 1, false, "Apples Bread Cheese")]
    [InlineData(0, 2, true, "Bread Apples Cheese")]
    [InlineData(0, 3, true, "Bread Cheese Apples")]
    [InlineData(2, 0, true, "Cheese Apples Bread")]
    [InlineData(2, 1, true, "Apples Cheese Bread")]
    [InlineData(2, 3, false, "Apples Bread Cheese")]
    [InlineData(1, 9, false, "Apples Bread Cheese")]
    [InlineData(1, -1, false, "Apples Bread Cheese")]
    public async Task MoveToSlot_CountsTheGapsAsTheyAreDrawn(int from, int slot, bool moved, string expected)
    {
        using TempApp app = await StartAsync("Apples", "Bread", "Cheese");
        IActiveListService lists = app.Get<IActiveListService>();

        Assert.Equal(moved, lists.MoveToSlot(lists.Entries[from], slot));

        Assert.Equal(expected.Split(' '), Names(app));
    }

    [Fact]
    public async Task TheOrder_SurvivesARestartARenameAndARefresh()
    {
        using TempApp app = await StartAsync("Apples", "Bread", "Cheese");
        IActiveListService lists = app.Get<IActiveListService>();
        lists.MoveToSlot(lists.Entries[2], 0);

        await app.Get<IListActions>().RenameAsync(lists.Entries[0], "Zucchini", Token);
        Assert.Equal(["Zucchini", "Apples", "Bread"], Names(app));

        await lists.RefreshAsync(Token);
        Assert.Equal(["Zucchini", "Apples", "Bread"], Names(app));

        Assert.Equal(["Zucchini", "Apples", "Bread"], await NamesAfterARestartAsync(app));
    }

    [Fact]
    public async Task ANewList_IsSortedByName_UntilOneWasMoved()
    {
        using TempApp app = await StartAsync("Bread", "Cheese");
        IActiveListService lists = app.Get<IActiveListService>();

        await app.Get<IListActions>().CreateAsync("Apples", Token);
        Assert.Equal(["Apples", "Bread", "Cheese"], Names(app));

        lists.MoveToSlot(lists.Entries[2], 0);
        await app.Get<IListActions>().CreateAsync("Beans", Token);
        await app.Get<IListActions>().CreateAsync("Almonds", Token);
        Assert.Equal(["Cheese", "Apples", "Bread", "Almonds", "Beans"], Names(app));
    }

    [Fact]
    public async Task EachDatabase_KeepsItsOwnOrder()
    {
        using TempApp app = await StartAsync("Apples", "Bread");
        IActiveListService lists = app.Get<IActiveListService>();
        IDatabaseSwitcher databases = app.Get<IDatabaseSwitcher>();
        lists.MoveToSlot(lists.Entries[1], 0);

        await databases.UseAsync(DatabaseKind.Remote, Token);
        await app.Get<IListActions>().CreateAsync("Milk", Token);
        await app.Get<IListActions>().CreateAsync("Nuts", Token);
        lists.MoveToSlot(lists.Entries[1], 0);
        Assert.Equal(["Nuts", "Milk"], Names(app));

        await databases.UseAsync(DatabaseKind.Local, Token);
        Assert.Equal(["Bread", "Apples"], Names(app));

        await databases.UseAsync(DatabaseKind.Remote, Token);
        Assert.Equal(["Nuts", "Milk"], Names(app));
    }

    [Fact]
    public async Task Catalogs_HaveTheirOwnOrder_WhichAPickFollows()
    {
        using TempApp app = await StartAsync("Apples", "Bread");
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);
        app.AddCatalog(CatalogsPageViewModelTests.Picnic);
        await app.Get<IActiveCatalogService>().ReloadAsync(Token);
        CatalogsPageViewModel page = app.Get<CatalogsPageViewModel>();
        ChooseCatalogPageViewModel choice = app.Get<ChooseCatalogPageViewModel>();

        page.Cards[1].MoveUpCommand.Execute(null);
        Assert.Equal(["Picnic", "Holidays"], page.Cards.Select(card => card.Name));
        Assert.Equal(["Picnic", "Holidays"], choice.Cards.Select(card => card.Entry.List.Name));
        Assert.Equal(["Apples", "Bread"], Names(app));

        page.Cards[0].MoveDownCommand.Execute(null);
        Assert.Equal(["Holidays", "Picnic"], page.Cards.Select(card => card.Name));
    }

    [Fact]
    public async Task AnOrderEditedByHand_DoesNotHideAnyList()
    {
        using TempApp app = await StartAsync("Apples", "Bread");
        IActiveListService lists = app.Get<IActiveListService>();
        string bread = lists.Entries[1].Id;

        await app.Get<ISettingsService>().UpdateAsync(
            settings => settings with { ListOrder = ["unknown", bread, bread] },
            Token);
        await lists.ReloadAsync(Token);

        Assert.Equal(["Bread", "Apples"], Names(app));
    }

    private static async Task<TempApp> StartAsync(params string[] names)
    {
        TempApp app = new(RecordingNavigation.Register);

        foreach (string name in names)
        {
            app.AddList($$"""{ "schemaVersion": 1, "name": "{{name}}", "categories": [] }""");
        }

        await app.Get<IActiveListService>().ReloadAsync(Token);

        return app;
    }

    private static IEnumerable<string> Names(TempApp app)
        => app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name);

    /// <summary>
    /// Reads the lists the way the next start would: from the database and the settings file.
    /// </summary>
    private static async Task<IEnumerable<string>> NamesAfterARestartAsync(TempApp app)
    {
        // Changing nothing waits for the write under way.
        await app.Get<ISettingsService>().UpdateAsync(settings => settings, Token);

        SettingsService settings = new(app.Get<DataLocation>());
        Assert.Null(await settings.LoadAsync(Token));
        IWorkspaceStore store = app.Get<IWorkspaceStore>();
        using SaveScheduler scheduler = new(store);
        ActiveListService lists = new(store, scheduler, settings, app.Get<BackgroundTasks>());
        await lists.ReloadAsync(Token);

        return lists.Entries.Select(entry => entry.List.Name);
    }
}
