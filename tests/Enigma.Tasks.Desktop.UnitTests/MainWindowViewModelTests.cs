using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels;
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
    public void InitializeAsync_WithNoList_OpensOnTheLibrary()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            RecordingShellNavigation shell = new();
            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = new(shell, app.Lists, infoBar, app.BuildActions(new ScriptedFilePicker(), infoBar), app.Initializer, app.Catalogs);

            await viewModel.InitializeAsync();

            Assert.True(shell.Started);
            Assert.Equal(ShellPage.Lists, shell.Current);
            Assert.Empty(infoBar.Shown);
            Assert.Equal("Lists", viewModel.WindowTitle);
        });
    }

    [Fact]
    public void InitializeAsync_WithAList_OpensOnItAndPutsItInTheTitle()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            await app.Store.CreateAsync("Liste Judith");

            RecordingShellNavigation shell = new();
            RecordingInfoBarService infoBar = new();
            MainWindowViewModel viewModel = new(shell, app.Lists, infoBar, app.BuildActions(new ScriptedFilePicker(), infoBar), app.Initializer, app.Catalogs);

            await viewModel.InitializeAsync();

            Assert.Equal(ShellPage.Checklist, shell.Current);
            Assert.Equal("Liste Judith — Lists", viewModel.WindowTitle);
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
            MainWindowViewModel viewModel = new(
                new RecordingShellNavigation(),
                app.Lists,
                infoBar,
                app.BuildActions(new ScriptedFilePicker(), infoBar), app.Initializer, app.Catalogs);

            await viewModel.InitializeAsync();

            InfoBar bar = Assert.Single(infoBar.Shown);
            Assert.Equal(InfoBarSeverity.Warning, bar.Severity);
            Assert.Equal("Unreadable files", bar.Title);
            Assert.Contains("cassee.json", bar.Message, System.StringComparison.Ordinal);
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
            MainWindowViewModel viewModel = new(
                shell,
                app.Lists,
                infoBar,
                app.BuildActions(new ScriptedFilePicker(), infoBar), app.Initializer, app.Catalogs);

            int added = await viewModel.ImportDroppedAsync(
                [TestLists.JudithJsonPath, TestLists.JudithMarkdownPath]);

            Assert.Equal(2, added);
            Assert.Equal(2, app.Lists.Entries.Count);
            Assert.Equal(ShellPage.Checklist, shell.Current);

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
            MainWindowViewModel viewModel = new(shell, app.Lists, infoBar, app.BuildActions(picker, infoBar), app.Initializer, app.Catalogs);

            // Ctrl+N
            await viewModel.NewListCommand.ExecuteAsync(null);
            Assert.Single(app.Lists.Entries);
            Assert.Equal(ShellPage.Checklist, shell.Current);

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
            MainWindowViewModel viewModel = new(
                new RecordingShellNavigation(),
                app.Lists,
                infoBar,
                app.BuildActions(new ScriptedFilePicker(), infoBar), app.Initializer, app.Catalogs);

            string stray = app.WriteRaw("pas-une-liste.txt", "bonjour");

            Assert.Equal(0, await viewModel.ImportDroppedAsync([stray]));
            Assert.Empty(app.Lists.Entries);
            Assert.Equal(InfoBarSeverity.Error, Assert.Single(infoBar.Shown).Severity);
        });
    }
}
