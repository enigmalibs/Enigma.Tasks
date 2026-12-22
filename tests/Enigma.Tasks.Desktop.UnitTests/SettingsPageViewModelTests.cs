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
/// The preferences: the theme, and the folder everything lives in.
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
            Assert.Equal(context.App.Root, context.Page.WorkspacePath);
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
    public void ChangingTheFolder_MovesTheApplicationToIt()
    {
        Run(async context =>
        {
            // A second folder, with a list already in it — what pointing the application at a
            // synced drive actually looks like.
            string other = Path.Combine(context.App.Root, "..", "autre");
            Directory.CreateDirectory(other);
            File.Copy(TestLists.JudithJsonPath, Path.Combine(other, "liste-judith.json"));

            await context.App.Store.CreateAsync("Ici");
            await context.App.Lists.ReloadAsync();
            Assert.Equal("Ici", Assert.Single(context.App.Lists.Entries).List.Name);

            context.Picker.FolderPath = other;
            await context.Page.ChangeWorkspaceCommand.ExecuteAsync(null);

            Assert.Equal(other, context.App.Settings.Current.WorkspacePath);
            Assert.Equal(other, context.Page.WorkspacePath);
            Assert.Equal("Liste Judith", Assert.Single(context.App.Lists.Entries).List.Name);
        });
    }

    [Fact]
    public void ChangingTheFolder_Cancelled_ChangesNothing()
    {
        Run(async context =>
        {
            context.Picker.FolderPath = null;

            await context.Page.ChangeWorkspaceCommand.ExecuteAsync(null);

            Assert.Equal(context.App.Root, context.App.Settings.Current.WorkspacePath);
        });
    }

    [Fact]
    public void RevealFolder_ShowsTheWorkspace()
    {
        Run(context =>
        {
            context.Page.RevealFolderCommand.Execute(null);

            Assert.Equal([context.App.Root], context.System.Opened);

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
            Picker = new ScriptedFilePicker();
            System = new RecordingSystemInterop();
            IListActions actions = App.BuildActions(Picker, new RecordingInfoBarService(), System);

            Page = new SettingsPageViewModel(App.Settings, Picker, actions);
        }

        public TempApp App { get; }

        public ScriptedFilePicker Picker { get; }

        public RecordingSystemInterop System { get; }

        public SettingsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
