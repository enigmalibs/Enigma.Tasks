using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The start-up work the shell does once, and what it tells the user about it.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellViewModelTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public async Task InitializeAsync_LoadsTheLists()
    {
        using TempApp app = new();
        app.WriteLegacyList("liste-judith.json", TestLists.ReadJudithJson());

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Single(app.Get<IActiveListService>().Entries);
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    [Fact]
    public async Task InitializeAsync_ReportsAnUnreadableFileByName()
    {
        using TempApp app = new();
        app.WriteLegacyList("cassee.json", "{ \"categories\": ");

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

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

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("2 list files could not be read and were left untouched.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task InitializeAsync_LoadsTheCatalogsToo()
    {
        using TempApp app = new();
        app.WriteLegacyList("liste-judith.json", TestLists.ReadJudithJson());
        app.WriteLegacyCatalog("holidays.json", CatalogsPageViewModelTests.Holidays);

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("Liste Judith", Assert.Single(app.Get<IActiveListService>().Entries).List.Name);
        Assert.Equal("Holidays", Assert.Single(app.Get<IActiveCatalogService>().Entries).List.Name);
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    [Fact]
    public async Task InitializeAsync_ReportsAnUnreadableCatalogFileByName()
    {
        using TempApp app = new();
        app.WriteLegacyCatalog("cassee.json", "{ \"categories\": ");

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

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

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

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
        Assert.Null(settings.Load());

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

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

        await app.Get<ShellViewModel>().InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.StartsWith("Your lists could not be read", app.Get<NotificationService>().Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InitializeAsync_ShowsTheSettingsWarning()
    {
        using TempApp app = new();

        await app.Get<ShellViewModel>().InitializeAsync("The saved preferences are empty; the default values are used.", TestContext.Current.CancellationToken);

        Assert.Equal("The saved preferences are empty; the default values are used.", app.Get<NotificationService>().Message);
    }

    [Fact]
    public async Task RefreshAsync_BeforeTheListsWereRead_DoesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        app.AddList(TestLists.ReadJudithJson());

        await app.Get<ShellViewModel>().RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Empty(app.Get<IActiveListService>().Entries);
        Assert.False(app.Get<NotificationService>().IsVisible);
    }

    [Fact]
    public async Task RefreshAsync_BringsWhatChangedElsewhere_AndLeavesAListThatIsGone()
    {
        using TempApp app = new(RecordingNavigation.Register);
        app.AddList(TestLists.ReadJudithJson());
        ShellViewModel shell = app.Get<ShellViewModel>();
        IActiveListService lists = app.Get<IActiveListService>();
        await shell.InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);
        lists.Open(lists.Entries[0]);
        IListRepository elsewhere = app.OpenElsewhere();

        await elsewhere.InsertAsync("theirs", ListKind.List, new TaskList("Theirs"), TestContext.Current.CancellationToken);
        await elsewhere.InsertAsync("holidays", ListKind.Catalog, new TaskList("Holidays"), TestContext.Current.CancellationToken);
        await shell.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Liste Judith", "Theirs"], lists.Entries.Select(entry => entry.List.Name));
        Assert.Single(app.Get<IActiveCatalogService>().Entries);
        Assert.Empty(((RecordingNavigation)app.Get<INavigationService>()).Resets);

        await elsewhere.DeleteAsync(lists.Current!.Id, TestContext.Current.CancellationToken);
        await shell.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Null(lists.Current);
        Assert.Equal([ShellPage.Lists], ((RecordingNavigation)app.Get<INavigationService>()).Resets);

        IActiveCatalogService catalogs = app.Get<IActiveCatalogService>();
        catalogs.Open(catalogs.Entries[0]);
        await elsewhere.DeleteAsync(catalogs.Current!.Id, TestContext.Current.CancellationToken);
        await shell.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Null(catalogs.Current);
        Assert.Equal([ShellPage.Lists, ShellPage.Catalogs], ((RecordingNavigation)app.Get<INavigationService>()).Resets);
    }

    [Fact]
    public async Task RefreshAsync_WhenTheDatabaseCannotBeRead_SaysSoAndKeepsTheLists()
    {
        using TempApp app = new(RecordingNavigation.Register);
        app.AddList(TestLists.ReadJudithJson());
        ShellViewModel shell = app.Get<ShellViewModel>();
        await shell.InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);
        app.BreakDatabase();

        await shell.RefreshAsync(TestContext.Current.CancellationToken);

        Assert.Single(app.Get<IActiveListService>().Entries);
        Assert.StartsWith("Your lists could not be read", app.Get<NotificationService>().Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// "Object _x is null" is not something a database says: it goes to the last resort, with its stack.
    /// </summary>
    [Fact]
    public async Task AMistakeInTheApplication_IsNotReportedAsAFailureOfTheDatabase()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using TempApp app = new(RecordingNavigation.Register);
        InvalidOperationException bug = new("Object _x is null.");
        await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, cancellationToken);
        ShellViewModel shell = app.Get<ShellViewModel>();
        IListActions actions = app.Get<IListActions>();
        app.RemoteRepository.Bug = bug;

        Assert.Same(bug, await Assert.ThrowsAsync<InvalidOperationException>(() => shell.InitializeAsync(cancellationToken: TestContext.Current.CancellationToken)));
        Assert.Same(bug, await Assert.ThrowsAsync<InvalidOperationException>(() => shell.RefreshAsync(TestContext.Current.CancellationToken)));
        Assert.Same(bug, await Assert.ThrowsAsync<InvalidOperationException>(() => actions.CreateAsync("New", cancellationToken)));
        Assert.Empty(shell.Notifications.Message);

        // The same calls on a server that is down.
        app.RemoteRepository.Bug = null;
        app.RemoteRepository.Failure = "The server could not be reached.";
        await shell.RefreshAsync(TestContext.Current.CancellationToken);
        Assert.Contains("The server could not be reached.", shell.Notifications.Message, StringComparison.Ordinal);

        shell.Notifications.Show("Something else");
        await actions.CreateAsync("New", cancellationToken);
        Assert.Contains("The server could not be reached.", shell.Notifications.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A save, a load and a change of database: each leaves its exception, and none of them the list's name.
    /// </summary>
    [Fact]
    public async Task WhatFails_IsLogged_WithoutTheNameOfTheList()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using TempApp app = new(RecordingNavigation.Register);
        app.AddList("""{ "name": "Birthday surprise", "categories": [] }""");
        ShellViewModel shell = app.Get<ShellViewModel>();
        await shell.InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);
        IActiveListService lists = app.Get<IActiveListService>();
        app.BreakDatabase();

        lists.Touch(lists.Entries[0]);
        await lists.FlushAsync(cancellationToken);
        await shell.RefreshAsync(TestContext.Current.CancellationToken);
        app.RemoteRepository.Failure = "The server could not be reached.";
        await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, cancellationToken);

        Assert.Equal(
            ["Saving a list failed", "Reading the lists failed", "Reading the database failed"],
            app.Log.Entries.Select(entry => entry.Message));
        Assert.All(app.Log.Entries, entry => Assert.IsAssignableFrom<ListStorageException>(entry.Exception), throwIfEmpty: true);
        Assert.DoesNotContain(app.Log.Entries, entry => entry.ToString().Contains("Birthday", StringComparison.Ordinal));
    }

    /// <summary>
    /// The first read starts as the shell is built, and nobody waits for it.
    /// </summary>
    [Fact]
    public void TheFirstRead_WhenItFailsUnexpectedly_IsReportedAndLogged()
    {
        InvalidOperationException bug = new("Object _x is null.");
        using TempApp app = new(services =>
        {
            services.AddSingleton<IWorkspaceInitializer>(new BrokenInitializer(bug));
            services.AddSingleton<INotificationService, RecordingNotifications>();
        });

        fixture.RunAsync(async () =>
        {
            App.CreateShell(app.Services);

            Assert.Equal(
                "Something went wrong. The last thing you did may not be complete.",
                await ((RecordingNotifications)app.Get<INotificationService>()).WaitForAsync(1));
            Assert.Same(bug, Assert.Single(app.Log.Entries).Exception);
        });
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

        await shell.InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);
        await shell.InitializeAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, reloads);
    }

    /// <summary>
    /// In the shop: the lists are there at once, whatever the server is waiting for, and it is asked again by itself.
    /// </summary>
    [Fact]
    public void WithACopy_TheListsAreThereBeforeTheServerAnswers_AndUpToDateOnceItDoes()
    {
        fixture.RunAsync(async () =>
        {
            ManualTime time = new();
            using TempApp app = new(services => services.AddSingleton<TimeProvider>(time));
            await app.KeepServerListsAsync("Trip");
            await app.Server.InsertAsync("New", ListKind.List, new TaskList("New"));
            TaskCompletionSource answer = new();
            app.RemoteRepository.ReadGate = answer.Task;
            app.RemoteRepository.Failure = "The server could not be reached.";
            ShellViewModel shell = app.Get<ShellViewModel>();
            IActiveListService lists = app.Get<IActiveListService>();

            await shell.InitializeAsync();
            Assert.Equal(["Trip"], lists.Entries.Select(entry => entry.List.Name));

            answer.SetResult();
            await Eventually.IsTrueAsync(() => time.Waiting > 0, "another attempt was planned");
            Assert.True(app.Get<ServerStatus>().IsOffline);
            Assert.False(shell.Notifications.IsVisible);

            // Nobody looks at it.
            shell.Pause();
            await Eventually.IsTrueAsync(() => time.Waiting == 0, "the wait was given up");
            shell.Resume();
            await Eventually.IsTrueAsync(() => time.Waiting > 0, "another attempt was planned");

            app.RemoteRepository.Failure = null;
            time.Advance(Reconnector.Interval);
            await Eventually.IsTrueAsync(() => lists.Entries.Count == 2, "the lists were read");
            Assert.False(app.Get<ServerStatus>().IsOffline);
        });
    }

    /// <summary>
    /// The first read of a slow server may end once the application is in the background.
    /// </summary>
    [Fact]
    public void InTheBackground_TheServerIsNotAskedAgain()
    {
        fixture.RunAsync(async () =>
        {
            ManualTime time = new();
            using TempApp app = new(services => services.AddSingleton<TimeProvider>(time));
            await app.KeepServerListsAsync("Trip");
            app.RemoteRepository.Failure = "The server could not be reached.";
            ShellViewModel shell = app.Get<ShellViewModel>();

            shell.Pause();
            await shell.InitializeAsync();
            await Eventually.IsTrueAsync(() => app.Get<ServerStatus>().IsOffline, "the server was asked");
            Assert.Equal(0, time.Waiting);

            shell.Resume();
            await Eventually.IsTrueAsync(() => time.Waiting > 0, "another attempt was planned");
        });
    }

    private sealed class BrokenInitializer(Exception bug) : IWorkspaceInitializer
    {
        public Task<IReadOnlyList<WorkspaceProblem>> InitializeAsync(CancellationToken cancellationToken = default)
            => Task.FromException<IReadOnlyList<WorkspaceProblem>>(bug);
    }
}
