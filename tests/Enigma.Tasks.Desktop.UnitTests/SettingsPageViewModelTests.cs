using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The preferences: the theme, and where everything is.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SettingsPageViewModelTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public SettingsPageViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void ThePageShowsWhereEverythingIs()
    {
        Run(context =>
        {
            Assert.Equal(context.App.Location.DatabasePath, context.Page.DatabasePath);
            Assert.Equal(context.App.Settings.SettingsPath, context.Page.SettingsPath);
            Assert.Equal(["System", "Dark", "Light"], context.Page.Themes.Select(option => option.Label));
            Assert.Equal(ThemePreference.Dark, context.Page.SelectedTheme.Value);
            Assert.False(string.IsNullOrWhiteSpace(context.Page.Version));

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void ChoosingATheme_RemembersIt()
    {
        Run(async context =>
        {
            context.Page.SelectedTheme = context.Page.Themes.Single(option => option.Value == ThemePreference.Light);

            await WaitUntil(() => context.App.Settings.Current.Theme == ThemePreference.Light);
            Assert.Equal(ThemePreference.Light, context.Page.SelectedTheme.Value);
        });
    }

    [Fact]
    public void RevealFolder_ShowsWhereTheDatabaseIs()
    {
        Run(context =>
        {
            context.Page.RevealFolderCommand.Execute(null);

            Assert.Equal([Path.GetDirectoryName(context.App.Location.DatabasePath)!], context.System.Opened);

            return Task.CompletedTask;
        });
    }

    private void Run(Func<SettingsContext, Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using SettingsContext context = new();
            await body(context);
        });

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The settings were not written in time.");
            await Task.Delay(5);
        }
    }

    private sealed class SettingsContext : IDisposable
    {
        public SettingsContext()
        {
            App = new TempApp();
            System = new RecordingSystemInterop();
            Page = new SettingsPageViewModel(
                App.Settings,
                App.Location,
                System,
                App.BuildRemoteForm(new RecordingInfoBarService(), new ScriptedContentDialogService()));
        }

        public TempApp App { get; }

        public RecordingSystemInterop System { get; }

        public SettingsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
