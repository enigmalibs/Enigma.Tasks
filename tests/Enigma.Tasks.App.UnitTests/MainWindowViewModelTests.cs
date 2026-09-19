using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.App.Navigation;
using Enigma.Tasks.App.UnitTests.Infrastructure;
using Enigma.Tasks.App.ViewModels;
using Xunit;

namespace Enigma.Tasks.App.UnitTests;

/// <summary>
/// What the shell does when it opens: read the workspace, land on the right page, and say so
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
            MainWindowViewModel viewModel = new(shell, app.Lists, infoBar);

            await viewModel.InitializeAsync();

            Assert.True(shell.Started);
            Assert.Equal(ShellPage.Lists, shell.Current);
            Assert.Empty(infoBar.Shown);
            Assert.Equal("Listes", viewModel.WindowTitle);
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
            MainWindowViewModel viewModel = new(shell, app.Lists, new RecordingInfoBarService());

            await viewModel.InitializeAsync();

            Assert.Equal(ShellPage.Checklist, shell.Current);
            Assert.Equal("Liste Judith — Listes", viewModel.WindowTitle);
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
            MainWindowViewModel viewModel = new(new RecordingShellNavigation(), app.Lists, infoBar);

            await viewModel.InitializeAsync();

            InfoBar bar = Assert.Single(infoBar.Shown);
            Assert.Equal(InfoBarSeverity.Warning, bar.Severity);
            Assert.Equal("Fichiers illisibles", bar.Title);
            Assert.Contains("cassee.json", bar.Message, System.StringComparison.Ordinal);
        });
    }
}
