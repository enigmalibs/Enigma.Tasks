using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The preferences: the theme, the language, and where everything is.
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
    public void ChoosingALanguage_RemembersIt()
    {
        Run(async context =>
        {
            Assert.Equal(["English", "Français"], context.Page.Languages.Select(option => option.Label));
            Assert.Equal(AppLanguage.English, context.Page.SelectedLanguage.Value);

            context.Page.SelectedLanguage = context.Page.Languages[1];

            await WaitUntil(() => context.App.Settings.Current.Language == AppLanguage.French);
            Assert.Equal(AppLanguage.French, context.Page.SelectedLanguage.Value);
        });
    }

    [Fact]
    public void AChoiceThatCannotBeSaved_AppliesAllTheSame_AndSaysSo()
    {
        Run(async context =>
        {
            context.App.BreakSettings();
            int told = 0;
            context.Page.PropertyChanged += (_, e) => told += e.PropertyName == nameof(SettingsPageViewModel.SelectedTheme) ? 1 : 0;

            context.Page.SelectedTheme = context.Page.Themes.Single(option => option.Value == ThemePreference.Light);

            InfoBar bar = await context.App.InfoBar.WaitForAsync(1);
            Assert.Equal((InfoBarSeverity.Error, "Something went wrong"), (bar.Severity, bar.Title));
            Assert.StartsWith("The preferences could not be saved (", bar.Message, StringComparison.Ordinal);
            Assert.Equal(ThemePreference.Light, context.Page.SelectedTheme.Value);
            Assert.Equal(1, told);
            Assert.IsType<SettingsNotSavedException>(Assert.Single(context.App.Log.Entries).Exception);

            // Going back is a choice like another, and so is a language.
            context.Page.SelectedTheme = context.Page.Themes.Single(option => option.Value == ThemePreference.Dark);
            await context.App.InfoBar.WaitForAsync(2);
            Assert.Equal(ThemePreference.Dark, context.App.Settings.Current.Theme);
            Assert.Equal(2, told);

            context.Page.SelectedLanguage = context.Page.Languages[1];
            await context.App.InfoBar.WaitForAsync(3);
            Assert.Equal(AppLanguage.French, context.Page.SelectedLanguage.Value);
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
            Page = App.Create<SettingsPageViewModel>(
                App.BuildDatabaseCard(new RecordingInfoBarService(), new ScriptedContentDialogService()),
                App.BuildBackup(new ScriptedFilePicker(), new RecordingInfoBarService()));
        }

        public TempApp App { get; }

        public SettingsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
