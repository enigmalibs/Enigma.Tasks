using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Tests.Shared;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What the shell does when it opens: read the lists, land on the right page, and say so
/// when a file could not be read.
/// </summary>
/// <remarks>
/// Headless because the recording InfoBar builds a real control to be configured, which is the
/// only way the test sees exactly what the user would have been shown.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class MainWindowViewModelTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public MainWindowViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void InitializeAsync_WithNoList_StartsOnTheLists()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            RecordingShellNavigation shell = new();
            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(shell, infoBar, app.BuildActions(new ScriptedFilePicker(), infoBar));

            await viewModel.InitializeAsync();

            Assert.True(shell.Started);
            Assert.Equal([ShellPage.Lists], shell.Visited);
            Assert.Empty(infoBar.Shown);
            Assert.Equal("Enigma Tasks", viewModel.WindowTitle);
        });
    }

    [Fact]
    public void InitializeAsync_OpensTheListOfLastTime_AndPutsItInTheTitle()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            WorkspaceEntry judith = await app.Store.CreateAsync("Liste Judith");
            await app.Settings.UpdateAsync(settings => settings with { LastListId = judith.Id });

            RecordingShellNavigation shell = new();
            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(shell, infoBar, app.BuildActions(new ScriptedFilePicker(), infoBar));

            await viewModel.InitializeAsync();

            Assert.Equal([ShellPage.Lists], shell.Visited);
            Assert.Equal("Liste Judith — Enigma Tasks", viewModel.WindowTitle);
        });
    }

    [Fact]
    public void InitializeAsync_ReportsAFileItCouldNotRead()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            await app.Store.CreateAsync("Bonne");
            app.WriteRaw("cassee.json", "{ nope");

            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(
                new RecordingShellNavigation(),
                infoBar,
                app.BuildActions(new ScriptedFilePicker(), infoBar));

            await viewModel.InitializeAsync();

            InfoBar bar = Assert.Single(infoBar.Shown);
            Assert.Equal(InfoBarSeverity.Warning, bar.Severity);
            Assert.Equal("Unreadable files", bar.Title);
            Assert.Contains("cassee.json", bar.Message, System.StringComparison.Ordinal);
        });
    }

    [Fact]
    public void InitializeAsync_WhenTheListsCannotBeRead_SaysSo_AndStartsTheShellAllTheSame()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            app.BreakDatabase();
            RecordingShellNavigation shell = new();
            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(shell, infoBar, app.BuildActions(new ScriptedFilePicker(), infoBar));

            await viewModel.InitializeAsync();

            Assert.Equal(InfoBarSeverity.Error, Assert.Single(infoBar.Shown).Severity);
            Assert.False(infoBar.Closed.IsCompleted);
            Assert.Equal([ShellPage.Lists], shell.Visited);
        });
    }

    [Fact]
    public void ImportDroppedAsync_AddsEveryDroppedListAndShowsTheLastOne()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            RecordingInfoBarService infoBar = new();
            RecordingShellNavigation shell = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(
                shell,
                infoBar,
                app.BuildActions(new ScriptedFilePicker(), infoBar));

            int added = await viewModel.ImportDroppedAsync(
                [TestLists.JudithJsonPath, TestLists.JudithMarkdownPath]);

            Assert.Equal(2, added);
            Assert.Equal(2, app.Lists.Entries.Count);
            Assert.NotNull(app.Lists.Current);
            Assert.Equal([ShellPage.Lists], shell.Visited);

            // Two files, one sentence.
            InfoBar bar = Assert.Single(infoBar.Shown);
            Assert.Equal(InfoBarSeverity.Success, bar.Severity);
            Assert.Contains("2 lists", bar.Message, System.StringComparison.Ordinal);
        });
    }

    [Fact]
    public void TheKeyboardShortcuts_DoWhatTheySay()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            RecordingInfoBarService infoBar = new();
            ScriptedFilePicker picker = new();
            RecordingShellNavigation shell = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(shell, infoBar, app.BuildActions(picker, infoBar));

            // Ctrl+N
            await viewModel.NewListCommand.ExecuteAsync(null);
            Assert.Same(Assert.Single(app.Lists.Entries), app.Lists.Current);
            Assert.Equal([ShellPage.Lists], shell.Visited);

            // Ctrl+O
            picker.OpenPath = TestLists.JudithJsonPath;
            await viewModel.ImportFileCommand.ExecuteAsync(null);
            Assert.Equal(2, app.Lists.Entries.Count);

            // Ctrl+S, on the list that import left open
            string destination = System.IO.Path.Combine(app.Root, "..", "export.json");
            picker.SavePath = destination;
            await viewModel.ExportJsonCommand.ExecuteAsync(null);
            Assert.Equal(
                TestLists.ReadJudithJson().TrimEnd('\n'),
                await System.IO.File.ReadAllTextAsync(destination));

            // Ctrl+Shift+S
            string markdown = System.IO.Path.Combine(app.Root, "..", "export.md");
            picker.SavePath = markdown;
            await viewModel.ExportMarkdownCommand.ExecuteAsync(null);
            Assert.StartsWith(
                "# Liste Judith",
                await System.IO.File.ReadAllTextAsync(markdown),
                System.StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ImportDroppedAsync_OfSomethingThatIsNotAList_ReportsItAndAddsNothing()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(
                new RecordingShellNavigation(),
                infoBar,
                app.BuildActions(new ScriptedFilePicker(), infoBar));

            string stray = app.WriteRaw("pas-une-liste.txt", "bonjour");

            Assert.Equal(0, await viewModel.ImportDroppedAsync([stray]));
            Assert.Empty(app.Lists.Entries);
            Assert.Equal(InfoBarSeverity.Error, Assert.Single(infoBar.Shown).Severity);
        });
    }

    /// <summary>
    /// Trying the same save again could only be refused again, so the lists are read again instead.
    /// </summary>
    [Fact]
    public void AListChangedElsewhere_IsReadAgainAndStaysOpen_WithOneWarning()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            (_, RecordingInfoBarService infoBar) = await StartWithAsync(app, "Trip", "Another");
            WorkspaceEntry stale = app.Lists.Entries.Single(entry => entry.List.Name == "Trip");
            app.Lists.Open(stale);
            await ChangeElsewhereAsync(app, stale.Id, "Their trip");

            app.Operations.AddCategory(stale.List, "Mine");
            app.Lists.Touch();
            await app.Lists.FlushAsync();
            await infoBar.WaitForAsync(1);

            WorkspaceEntry open = app.Lists.Current!;
            Assert.NotSame(stale, open);
            Assert.Equal(stale.Id, open.Id);
            Assert.Equal("Their trip", open.List.Name);
            Assert.Empty(open.List.Categories);

            InfoBar bar = Assert.Single(infoBar.Shown);
            Assert.Equal(InfoBarSeverity.Warning, bar.Severity);
            Assert.Equal("Changed elsewhere", bar.Title);
            Assert.Equal(
                "Someone else changed \"Trip\" in the meantime, so your last change was not saved. The lists were read again.",
                bar.Message);

            // The one that was read again can be saved.
            app.Operations.AddCategory(open.List, "Mine");
            app.Lists.Touch();
            await app.Lists.FlushAsync();
            Assert.Equal("Mine", Assert.Single((await app.StoredAsync(open.Id))!.Categories).Name);
        });
    }

    [Fact]
    public void RenamingAListChangedElsewhere_ReadsItAgain()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            (_, RecordingInfoBarService infoBar) = await StartWithAsync(app, "Trip");
            WorkspaceEntry stale = app.Lists.Current!;
            await ChangeElsewhereAsync(app, stale.Id, "Their trip");

            Assert.False(await app.BuildActions(new ScriptedFilePicker(), infoBar).RenameAsync(stale, "My trip"));

            Assert.Equal("Their trip", app.Lists.Current?.List.Name);
            Assert.Equal("Changed elsewhere", Assert.Single(infoBar.Shown).Title);
        });
    }

    /// <summary>
    /// "Object _x is null" is not something a database says: it goes to the last resort, with its stack.
    /// </summary>
    [Fact]
    public void AMistakeInTheApplication_IsNotReportedAsAFailureOfTheDatabase()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            InvalidOperationException bug = new("Object _x is null.");
            await app.Switcher.UseAsync(DatabaseKind.Remote);
            MainWindowViewModel viewModel = app.Get<MainWindowViewModel>();
            app.RemoteRepository.Bug = bug;

            Assert.Same(bug, await Assert.ThrowsAsync<InvalidOperationException>(
                () => viewModel.InitializeAsync(TestContext.Current.CancellationToken)));
            Assert.Equal(ShellPage.Lists, app.Get<IShellNavigation>().Current);
            Assert.Same(bug, await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.RefreshCommand.ExecuteAsync(null)));
            Assert.Same(bug, await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.NewListCommand.ExecuteAsync(null)));
            Assert.Empty(app.InfoBar.Shown);

            // The same calls on a server that is down.
            app.RemoteRepository.Bug = null;
            app.RemoteRepository.Failure = "The server could not be reached.";
            await viewModel.InitializeAsync();
            await viewModel.RefreshCommand.ExecuteAsync(null);
            await viewModel.NewListCommand.ExecuteAsync(null);

            Assert.Equal(
                Enumerable.Repeat("The server could not be reached.", 3),
                app.InfoBar.Shown.Select(infoBar => infoBar.Message));
        });
    }

    /// <summary>
    /// A save, a load and a change of database: each leaves its exception, and the file says so.
    /// </summary>
    [Fact]
    public void WhatFails_IsInTheLogFile_WithoutTheNameOfTheList()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            (MainWindowViewModel viewModel, _) = await StartWithAsync(app, "Birthday surprise");
            app.BreakDatabase();

            app.Lists.Touch();
            await app.Lists.FlushAsync();
            await viewModel.RefreshCommand.ExecuteAsync(null);
            app.RemoteRepository.Failure = "The server could not be reached.";
            await app.Switcher.UseAsync(DatabaseKind.Remote);

            Assert.Equal(
                ["Saving a list failed", "Reading the lists failed", "Reading the database failed"],
                app.Log.Entries.Select(entry => entry.Message));
            Assert.All(app.Log.Entries, entry => Assert.IsAssignableFrom<ListStorageException>(entry.Exception), throwIfEmpty: true);

            string file = await File.ReadAllTextAsync(app.Location.LogPath);
            Assert.Contains("Saving a list failed", file, StringComparison.Ordinal);
            Assert.Contains("   at Enigma.Tasks.Core.Workspace.WorkspaceStore.SaveAsync(", file, StringComparison.Ordinal);
            Assert.DoesNotContain("Birthday", file, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// A save is refused, and the lists cannot be read again for a reason nobody expected.
    /// </summary>
    [Fact]
    public void AReportOfASave_ThatFailsItself_IsReportedAndLogged()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            await app.Switcher.UseAsync(DatabaseKind.Remote);
            await StartWithAsync(app, "Trip");
            WorkspaceEntry open = app.Lists.Current!;
            StoredList stored = Assert.Single(await app.Server.GetAllAsync(ListKind.List));
            await app.Server.UpdateAsync(stored.Id, stored.List, stored.Version);
            InvalidOperationException bug = new("Object _x is null.");
            app.Lists.SaveFailed += (_, _) => app.RemoteRepository.Bug = bug;

            app.Lists.Touch(open);
            await app.Lists.FlushAsync();

            Assert.Equal(
                "Something went wrong. The last thing you did may not be complete.",
                (await app.InfoBar.WaitForAsync(1)).Message);
            Assert.Same(bug, Assert.Single(app.Log.Entries, entry => entry.Level == LogLevel.Error).Exception);
        });
    }

    [Fact]
    public void Refresh_BringsWhatSomebodyElseAdded_ToTheListsAndTheCatalogs()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            (MainWindowViewModel viewModel, RecordingInfoBarService infoBar) = await StartWithAsync(app, "Trip");
            IListRepository elsewhere = app.OpenElsewhere();
            await elsewhere.InsertAsync("theirs", ListKind.List, new TaskList("Theirs"));
            await elsewhere.InsertAsync("holidays", ListKind.Catalog, new TaskList("Holidays"));

            await viewModel.RefreshCommand.ExecuteAsync(null);

            Assert.Equal(["Theirs", "Trip"], app.Lists.Entries.Select(entry => entry.List.Name));
            Assert.Equal(["Holidays"], app.Catalogs.Entries.Select(entry => entry.List.Name));
            Assert.Equal("Trip", app.Lists.Current?.List.Name);
            Assert.Empty(infoBar.Shown);
        });
    }

    [Fact]
    public void WithACopy_TheWindowOpensOnTheListBeforeTheServerAnswers_AndIsUpToDateOnceItDoes()
    {
        _avalonia.RunAsync(async () =>
        {
            ManualTime time = new();
            using TempApp app = new(time: time);
            await app.KeepServerListsAsync("Trip");
            await app.Settings.UpdateAsync(settings => settings with { LastListId = "Trip" });
            await app.Server.InsertAsync("New", ListKind.List, new TaskList("New"));
            TaskCompletionSource answer = new();
            app.RemoteRepository.ReadGate = answer.Task;
            app.RemoteRepository.Failure = "The server could not be reached.";
            MainWindowViewModel viewModel = app.Get<MainWindowViewModel>();
            RecordingShellNavigation shell = Assert.IsType<RecordingShellNavigation>(app.Get<IShellNavigation>());

            Task opening = viewModel.InitializeAsync();
            await Eventually.IsTrueAsync(() => shell.Started, "the first page was shown");
            Assert.Equal([ShellPage.Lists], shell.Visited);
            Assert.False(opening.IsCompleted);
            Assert.Equal("Trip", app.Lists.Current?.List.Name);

            answer.SetResult();
            await opening;
            Assert.True(app.Get<ServerStatus>().IsOffline);
            Assert.Equal("Trip", Assert.Single(app.Lists.Entries).List.Name);

            app.RemoteRepository.Failure = null;
            await Eventually.IsTrueAsync(() => time.Waiting > 0, "another attempt was planned");
            time.Advance(Reconnector.Interval);
            await Eventually.IsTrueAsync(() => app.Lists.Entries.Count == 2, "the lists were read");
            Assert.False(app.Get<ServerStatus>().IsOffline);
            Assert.Equal("Trip", app.Lists.Current?.List.Name);
        });
    }

    [Fact]
    public void Refresh_WhenTheDatabaseCannotBeRead_SaysSoAndKeepsTheLists()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            (MainWindowViewModel viewModel, RecordingInfoBarService infoBar) = await StartWithAsync(app, "Trip");
            app.BreakDatabase();

            await viewModel.RefreshCommand.ExecuteAsync(null);

            Assert.Equal("Trip", Assert.Single(app.Lists.Entries).List.Name);
            InfoBar bar = Assert.Single(infoBar.Shown);
            Assert.Equal("Your lists could not be read", bar.Title);
            Assert.Equal(InfoBarSeverity.Error, bar.Severity);
        });
    }

    /// <summary>
    /// The read answers with the list as it was before the change: it must not undo it on screen, nor make
    /// the next change look as if somebody else had been there.
    /// </summary>
    [Fact]
    public void AChangeMadeWhileTheListsAreRead_IsKept()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            (_, RecordingInfoBarService infoBar) = await StartWithAsync(app, "Trip");

            Task refresh = app.Lists.RefreshAsync();
            app.Operations.AddCategory(app.Lists.Current!.List, "First");
            app.Lists.Touch();
            await refresh;

            app.Operations.AddCategory(app.Lists.Current!.List, "Second");
            app.Lists.Touch();
            await app.Lists.FlushAsync();

            Assert.Equal(
                ["First", "Second"],
                (await app.StoredAsync(app.Lists.Current.Id))!.Categories.Select(category => category.Name));
            Assert.Empty(infoBar.Shown);
        });
    }

    /// <summary>
    /// Starts the application on some lists, and opens the first one.
    /// </summary>
    private static async Task<(MainWindowViewModel ViewModel, RecordingInfoBarService InfoBar)> StartWithAsync(
        TempApp app,
        params string[] names)
    {
        foreach (string name in names)
        {
            await app.Store.CreateAsync(name);
        }

        RecordingInfoBarService infoBar = new();
        MainWindowViewModel viewModel = app.Create<MainWindowViewModel>(
            new RecordingShellNavigation(),
            infoBar,
            app.BuildActions(new ScriptedFilePicker(), infoBar));
        await viewModel.InitializeAsync();
        app.Lists.Open(app.Lists.Entries[0]);

        return (viewModel, infoBar);
    }

    private static async Task ChangeElsewhereAsync(TempApp app, string id, string name)
    {
        IListRepository elsewhere = app.OpenElsewhere();
        StoredList stored = (await elsewhere.GetAllAsync(ListKind.List)).Single(list => list.Id == id);
        stored.List.Name = name;

        Assert.Equal(UpdateResult.Saved, await elsewhere.UpdateAsync(id, stored.List, stored.Version));
    }
}
