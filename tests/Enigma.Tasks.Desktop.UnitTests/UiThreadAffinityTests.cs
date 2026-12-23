using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Core.Settings;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What reaches the user interface when the settings service reports a change — which it does
/// from whichever thread finished writing the file, never the one that asked for the change.
/// </summary>
/// <remarks>
/// <para>
/// The bug these tests hold shut: <c>App</c> repainted the theme straight from
/// <see cref="ISettingsService.Changed"/>, so an <see cref="AvaloniaObject"/> was written from a
/// thread-pool thread. Avalonia answered with "The calling thread cannot access this object
/// because a different thread owns it", and because opening a list is also a settings write —
/// the application remembers which list was open — that exception surfaced to the user as
/// <em>Importation impossible</em> on the library page.
/// </para>
/// <para>
/// The rest of the suite drives ViewModels without the application's own theme subscription,
/// which is exactly why it said nothing about this. These tests wire it the way
/// <c>App.OnFrameworkInitializationCompleted</c> does.
/// </para>
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class UiThreadAffinityTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public UiThreadAffinityTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void ImportingAFile_WithTheThemeWiredUp_Succeeds()
    {
        Run(async app =>
        {
            global::Enigma.Tasks.Desktop.App.ObserveTheme(app.Settings);

            ScriptedFilePicker picker = new() { OpenPath = TestLists.JudithJsonPath };
            RecordingInfoBarService infoBar = new();
            ListsPageViewModel page = new(
                app.Lists,
                app.BuildActions(picker, infoBar),
                new ScriptedContentDialogService(),
                new RecordingShellNavigation(),
                new PickSession(new RecordingShellNavigation()),
                app.BuildCatalogActions(picker, infoBar));

            await page.ImportFileCommand.ExecuteAsync(null);

            // The whole bug in one assertion: this used to be Error, reading
            // "\"liste-judith.json\": The calling thread cannot access this object…".
            InfoBar shown = Assert.Single(infoBar.Shown);
            Assert.Equal(InfoBarSeverity.Success, shown.Severity);
            Assert.Equal("Liste Judith", Assert.Single(page.Cards).Name);
            Assert.Same(Assert.Single(app.Lists.Entries), app.Lists.Current);
        });
    }

    [Fact]
    public void AThemeChosenOnABackgroundThread_IsPaintedOnTheUiThread()
    {
        Run(async app =>
        {
            global::Enigma.Tasks.Desktop.App.ObserveTheme(app.Settings);
            Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);

            // Raised from a pool thread on purpose: the handler must not care where it is called.
            await Task.Run(() => app.Settings.UpdateAsync(settings => settings with
            {
                Theme = ThemePreference.Light,
            }));

            await WaitUntil(() => Application.Current!.RequestedThemeVariant == ThemeVariant.Light);
        });
    }

    [Fact]
    public void TheSettingsPage_IsToldAboutAChangeOnTheUiThread()
    {
        Run(async app =>
        {
            SettingsPageViewModel page = new(
                app.Settings,
                app.Location,
                app.BuildDatabaseCard(new RecordingInfoBarService(), new ScriptedContentDialogService()),
                app.BuildBackup(new ScriptedFilePicker(), new RecordingInfoBarService()));

            List<(string? Name, bool OnUiThread)> notified = [];
            page.PropertyChanged += (_, e) => notified.Add((e.PropertyName, Dispatcher.UIThread.CheckAccess()));

            await Task.Run(() => app.Settings.UpdateAsync(settings => settings with
            {
                Theme = ThemePreference.Light,
            }));

            await WaitUntil(() => notified.Count > 0);

            Assert.Contains(nameof(SettingsPageViewModel.SelectedTheme), notified.Select(entry => entry.Name));
            Assert.All(notified, entry => Assert.True(entry.OnUiThread, $"{entry.Name} off the UI thread"));
        });
    }

    /// <summary>
    /// Runs a test body on the Avalonia UI thread over a throwaway installation, and puts the
    /// application's theme back afterwards — it is process-wide state the whole headless
    /// collection shares.
    /// </summary>
    /// <param name="body">The test.</param>
    private void Run(Func<TempApp, Task> body)
        => _avalonia.RunAsync(async () =>
        {
            ThemeVariant? restore = Application.Current?.RequestedThemeVariant;

            using TempApp app = new();

            try
            {
                await body(app);
            }
            finally
            {
                if (Application.Current is { } application)
                {
                    application.RequestedThemeVariant = restore;
                }
            }
        });

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The user interface was never told.");
            await Task.Delay(5);
        }
    }
}
