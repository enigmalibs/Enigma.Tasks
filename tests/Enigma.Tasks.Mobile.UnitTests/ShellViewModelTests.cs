using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The start-up work the shell does once, and what it tells the user about it.
/// </summary>
public sealed class ShellViewModelTests
{
    [Fact]
    public async Task InitializeAsync_LoadsTheLists()
    {
        using TempApp app = new();
        app.WriteLegacyList("liste-judith.json", TestLists.ReadJudithJson());

        await app.Get<ShellViewModel>().InitializeAsync();

        Assert.Single(app.Get<IActiveListService>().Entries);
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    [Fact]
    public async Task InitializeAsync_ReportsAnUnreadableFileByName()
    {
        using TempApp app = new();
        app.WriteLegacyList("cassee.json", "{ \"categories\": ");

        await app.Get<ShellViewModel>().InitializeAsync();

        NotificationService notifications = app.Get<NotificationService>();
        Assert.True(notifications.IsVisible);
        Assert.StartsWith("cassee.json could not be read and was left untouched", notifications.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InitializeAsync_CountsSeveralUnreadableFiles()
    {
        using TempApp app = new();
        app.WriteLegacyList("une.json", "nope");
        app.WriteLegacyList("deux.json", "nope");

        await app.Get<ShellViewModel>().InitializeAsync();

        Assert.Equal("2 list files could not be read and were left untouched.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task InitializeAsync_LoadsTheCatalogsToo()
    {
        using TempApp app = new();
        app.WriteLegacyList("liste-judith.json", TestLists.ReadJudithJson());
        app.WriteLegacyCatalog("holidays.json", CatalogsPageViewModelTests.Holidays);

        await app.Get<ShellViewModel>().InitializeAsync();

        Assert.Equal("Liste Judith", Assert.Single(app.Get<IActiveListService>().Entries).List.Name);
        Assert.Equal("Holidays", Assert.Single(app.Get<IActiveCatalogService>().Entries).List.Name);
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    [Fact]
    public async Task InitializeAsync_ReportsAnUnreadableCatalogFileByName()
    {
        using TempApp app = new();
        app.WriteLegacyCatalog("cassee.json", "{ \"categories\": ");

        await app.Get<ShellViewModel>().InitializeAsync();

        Assert.StartsWith("cassee.json could not be read and was left untouched", app.Get<NotificationService>().Message, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(app.CatalogRoot, "cassee.json")));
    }

    /// <summary>
    /// The snackbar shows one message at a time, so the problems of lists and catalogs are counted together.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_CountsUnreadableListAndCatalogFilesTogether()
    {
        using TempApp app = new();
        app.WriteLegacyList("une.json", "nope");
        app.WriteLegacyCatalog("deux.json", "nope");

        await app.Get<ShellViewModel>().InitializeAsync();

        Assert.Equal("2 list files could not be read and were left untouched.", app.Get<NotificationService>().Message);
    }

    /// <summary>
    /// An update over a version that kept files: its lists, its catalogs and what was folded in each
    /// come along, and its files stay where they were.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_AfterAnUpdate_KeepsListsCatalogsAndFolds()
    {
        using TempApp app = new();
        string list = app.WriteLegacyList("holidays.json", TestLists.ReadJudithJson());
        string catalog = app.WriteLegacyCatalog("holidays.json", CatalogsPageViewModelTests.Holidays);
        app.WriteSettings("""
            {
              "theme": "light",
              "collapsedCategories": { "holidays.json": ["in-the-list"], "catalog:holidays.json": ["in-the-catalog"] }
            }
            """);
        ISettingsService settings = app.Get<ISettingsService>();
        Assert.Null(await settings.LoadAsync(TestContext.Current.CancellationToken));

        await app.Get<ShellViewModel>().InitializeAsync();

        WorkspaceEntry keptList = Assert.Single(app.Get<IActiveListService>().Entries);
        WorkspaceEntry keptCatalog = Assert.Single(app.Get<IActiveCatalogService>().Entries);
        Assert.Equal("Liste Judith", keptList.List.Name);
        Assert.Equal("Holidays", keptCatalog.List.Name);
        Assert.Equal(["in-the-list"], settings.Current.CollapsedIn(keptList.Id));
        Assert.Equal(["in-the-catalog"], settings.Current.CollapsedIn(keptCatalog.Id));
        Assert.Equal(ThemePreference.Light, settings.Current.Theme);
        Assert.True(File.Exists(list));
        Assert.True(File.Exists(catalog));
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    [Fact]
    public async Task InitializeAsync_WhenTheDatabaseCannotBeOpened_SaysSo()
    {
        using TempApp app = new();
        app.BreakDatabase();

        await app.Get<ShellViewModel>().InitializeAsync();

        Assert.StartsWith("Your lists could not be read", app.Get<NotificationService>().Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InitializeAsync_ShowsTheSettingsWarning()
    {
        using TempApp app = new();

        await app.Get<ShellViewModel>().InitializeAsync("The saved preferences are empty; the default values are used.");

        Assert.Equal("The saved preferences are empty; the default values are used.", app.Get<NotificationService>().Message);
    }

    /// <summary>
    /// An activity re-created by Android builds a new shell around the same ViewModel; the lists are
    /// not read a second time.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_RunsOnce()
    {
        using TempApp app = new();
        ShellViewModel shell = app.Get<ShellViewModel>();
        int reloads = 0;
        app.Get<IActiveListService>().EntriesChanged += (_, _) => reloads++;

        await shell.InitializeAsync();
        await shell.InitializeAsync();

        Assert.Equal(1, reloads);
    }
}
