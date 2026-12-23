using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Settings page's backup: everything to a file, and files to the database in use.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class BackupViewModelTests(HeadlessAvaloniaFixture fixture)
{
    private const string TwoAndOne = """
        {
          "format": "enigma-tasks-backup",
          "lists": [ { "name": "One", "categories": [] }, { "name": "Two", "categories": [] } ],
          "catalogs": [ { "name": "Holidays", "categories": [] } ]
        }
        """;

    private const string OneMore = """{ "format": "enigma-tasks-backup", "lists": [ { "name": "Three", "categories": [] } ] }""";

    private const string AList = """{ "name": "A list", "categories": [] }""";

    [Fact]
    public async Task Exporting_WritesEverything_AnEditThatWasStillPendingIncluded()
    {
        InMemoryFile file = new("backup.json");
        FakeFilePicker picker = new() { SaveTarget = file };
        using TempApp app = await StartAsync(picker);
        IActiveListService lists = app.Get<IActiveListService>();
        lists.Open(lists.Entries[0]);
        app.Get<ListOperations>().AddCategory(lists.Entries[0].List, "Habits");
        lists.Touch();

        await app.Get<BackupViewModel>().ExportCommand.ExecuteAsync(null);

        BackupContent content = BackupFile.Read(Encoding.UTF8.GetString(file.Content), app.Get<ListJsonSerializer>());
        Assert.Equal("Habits", Assert.Single(Assert.Single(content.Lists).Categories).Name);
        Assert.Equal("Enigma.Tasks backup.json", picker.SuggestedName);
        Assert.True(file.IsDisposed);
        Assert.Equal(["1 lists and 0 catalogs exported."], Shown(app));
    }

    [Fact]
    public async Task NothingPicked_DoesNothing()
    {
        using TempApp app = await StartAsync(new FakeFilePicker());
        BackupViewModel backup = app.Get<BackupViewModel>();

        await backup.ExportCommand.ExecuteAsync(null);
        await backup.ImportCommand.ExecuteAsync(null);

        Assert.Empty(Shown(app));
        Assert.False(backup.IsBusy);
        Assert.Equal(["Here"], Names(app));
    }

    /// <summary>
    /// The file picked may be the previous backup, and opening it for writing empties it.
    /// </summary>
    [Fact]
    public async Task AnExportThatCannotReadTheDatabase_LeavesTheFileAsItWas()
    {
        InMemoryFile file = new("backup.json", Encoding.UTF8.GetBytes(TwoAndOne));
        using TempApp app = await StartAsync(new FakeFilePicker { SaveTarget = file });
        await UseRemoteAsync(app);
        app.RemoteRepository.Failure = "The server could not be reached.";

        await app.Get<BackupViewModel>().ExportCommand.ExecuteAsync(null);

        Assert.Equal(TwoAndOne, Encoding.UTF8.GetString(file.Content));
        Assert.True(file.IsDisposed);
        Assert.Equal(["The backup could not be written: The server could not be reached."], Shown(app));
    }

    [Fact]
    public async Task ImportingTwoFiles_AddsBoth_AndReportsTheSum()
    {
        FakeFilePicker picker = Picking(("a.json", TwoAndOne), ("b.json", OneMore));
        using TempApp app = await StartAsync(picker);

        await app.Get<BackupViewModel>().ImportCommand.ExecuteAsync(null);

        Assert.Equal(["Here", "One", "Three", "Two"], Names(app));
        Assert.Equal(["Holidays"], app.Get<IActiveCatalogService>().Entries.Select(entry => entry.List.Name));
        Assert.Equal(["3 lists and 1 catalogs added."], Shown(app));
        Assert.All(picker.ToOpen, file => Assert.True(file.IsDisposed));
    }

    [Fact]
    public async Task Importing_GoesToTheDatabaseInUse()
    {
        using TempApp app = await StartAsync(Picking(("a.json", OneMore)));
        await UseRemoteAsync(app);

        await app.Get<BackupViewModel>().ImportCommand.ExecuteAsync(null);

        Assert.Equal(["Three"], (await app.Server.GetAllAsync(ListKind.List, TestContext.Current.CancellationToken)).Select(stored => stored.List.Name));
        Assert.Equal(["Three"], Names(app));
    }

    [Fact]
    public async Task AFileThatIsOneList_IsRefused_AndNothingMoves()
    {
        using TempApp app = await StartAsync(Picking(("list.json", AList)));
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry here = lists.Entries[0];

        await app.Get<BackupViewModel>().ImportCommand.ExecuteAsync(null);

        Assert.Same(here, Assert.Single(lists.Entries));
        Assert.Equal(
            ["list.json could not be imported: This file is one list, not a backup: import it from the lists page."],
            Shown(app));
    }

    [Fact]
    public async Task ARefusedFile_StopsThere_AndWhatCameBeforeIsKeptAndTold()
    {
        FakeFilePicker picker = Picking(("a.json", OneMore), ("list.json", AList), ("b.json", TwoAndOne));
        using TempApp app = await StartAsync(picker);

        await app.Get<BackupViewModel>().ImportCommand.ExecuteAsync(null);

        Assert.Equal(["Here", "Three"], Names(app));
        string shown = Assert.Single(Shown(app));
        Assert.StartsWith("1 lists and 0 catalogs added.", shown, System.StringComparison.Ordinal);
        Assert.Contains("list.json could not be imported: ", shown, System.StringComparison.Ordinal);
        Assert.All(picker.ToOpen, file => Assert.True(file.IsDisposed));
    }

    [Fact]
    public async Task ADatabaseThatFailsPartWay_IsReportedOnce_AndWhatArrivedIsShown()
    {
        using TempApp app = await StartAsync(Picking(("a.json", TwoAndOne)));
        await UseRemoteAsync(app);
        app.RemoteRepository.RefusedKind = ListKind.Catalog;

        await app.Get<BackupViewModel>().ImportCommand.ExecuteAsync(null);

        Assert.Equal(["One", "Two"], Names(app));
        Assert.Equal(["a.json could not be imported: Nothing can be added."], Shown(app));
    }

    [Theory]
    [InlineData(ThemePreference.Light, "#1E1F22")]
    [InlineData(ThemePreference.Dark, "#BCBEC4")]
    public void TheSettingsPage_ShowsTheCard_AndTheTwoCardsExcludeEachOther(ThemePreference theme, string foreground)
    {
        FakeFilePicker picker = new() { SaveTarget = new InMemoryFile("backup.json") };
        using TempApp app = new(services => services.AddSingleton<IFilePicker>(picker));

        fixture.RunAsync(async () =>
        {
            App.ApplyTheme(theme);
            ShellView shell = App.CreateShell(app.Services);
            Window window = new() { Width = 400, Height = 1100, Content = shell };
            window.Show();
            await app.Get<ShellViewModel>().InitializeAsync();
            await app.Get<ListsPageViewModel>().SettingsCommand.ExecuteAsync(null);
            window.UpdateLayout();
            SettingsPage page = Assert.IsType<SettingsPage>(((ShellNavigationPage)shell.NavigationHost.Page!).NavigationStack[^1]);

            Assert.Equal(Color.Parse(foreground), Assert.IsAssignableFrom<ISolidColorBrush>(page.Foreground).Color);
            TextBlock hint = page.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.BackupHint);
            Assert.True(hint.IsEffectivelyVisible);
            Assert.True(hint.Bounds.Width <= 400);
            Button export = page.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Export everything"));
            Button import = page.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Import a backup"));
            ToggleSwitch toggle = Assert.Single(page.GetVisualDescendants().OfType<ToggleSwitch>());
            Assert.All([export, import], button => Assert.True(button.IsEffectivelyVisible && button.Bounds.Height >= 48));

            // Reading the other database: no backup of it yet.
            SettingsPageViewModel settings = app.Get<SettingsPageViewModel>();
            TaskCompletionSource answer = new();
            app.RemoteRepository.ReadGate = answer.Task;
            toggle.IsChecked = true;
            Assert.Equal((false, false), (export.IsEffectivelyEnabled, import.IsEffectivelyEnabled));
            answer.SetResult();
            await settings.LastSwitch;
            Assert.Equal((true, true), (export.IsEffectivelyEnabled, import.IsEffectivelyEnabled));

            // A backup running: the database stays the same one.
            answer = new TaskCompletionSource();
            app.RemoteRepository.ReadGate = answer.Task;
            Task running = settings.Backup.ExportCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((false, false, false), (toggle.IsEffectivelyEnabled, export.IsEffectivelyEnabled, import.IsEffectivelyEnabled));
            answer.SetResult();
            await running;
            Assert.Equal((true, true, true), (toggle.IsEffectivelyEnabled, export.IsEffectivelyEnabled, import.IsEffectivelyEnabled));

            window.Close();
            App.ApplyTheme(ThemePreference.System);
        });
    }

    /// <summary>
    /// Starts with one list on the phone, read, and nothing on the server.
    /// </summary>
    private static async Task<TempApp> StartAsync(FakeFilePicker picker)
    {
        TempApp app = new(services =>
        {
            picker.Register(services);
            services.AddSingleton<INotificationService, RecordingNotifications>();
        });
        await app.Get<IWorkspaceStore>().CreateAsync("Here");
        await app.Get<IActiveListService>().ReloadAsync();

        return app;
    }

    private static async Task UseRemoteAsync(TempApp app)
        => Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote));

    private static FakeFilePicker Picking(params (string Name, string Content)[] files)
    {
        FakeFilePicker picker = new();
        picker.ToOpen.AddRange(files.Select(file => new InMemoryFile(file.Name, Encoding.UTF8.GetBytes(file.Content))));

        return picker;
    }

    private static IEnumerable<string> Names(TempApp app) => app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name);

    private static List<string> Shown(TempApp app) => ((RecordingNotifications)app.Get<INotificationService>()).Shown;
}
