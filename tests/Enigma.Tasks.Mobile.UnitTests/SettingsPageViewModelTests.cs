using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Settings page: the theme choice, saved and applied live, and what the page says about the lists
/// and the version.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SettingsPageViewModelTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ByDefault_FollowsThePhone()
    {
        using TempApp app = new(RecordingNavigation.Register);

        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        Assert.True(page.IsSystemTheme);
        Assert.False(page.IsLightTheme);
        Assert.False(page.IsDarkTheme);
    }

    [Fact]
    public async Task ChoosingDark_SavesItAndMovesTheRadioButtons()
    {
        using TempApp app = new(RecordingNavigation.Register);
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        page.IsDarkTheme = true;
        await page.LastChange;

        Assert.Equal(ThemePreference.Dark, app.Get<ISettingsService>().Current.Theme);
        Assert.True(page.IsDarkTheme);
        Assert.False(page.IsSystemTheme);
        Assert.Contains(
            "\"theme\": \"Dark\"",
            await File.ReadAllTextAsync(app.Get<ISettingsService>().SettingsPath, TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// English until something else is chosen, whatever the phone speaks.
    /// </summary>
    [Fact]
    public async Task ChoosingFrench_SavesItAndMovesTheRadioButtons()
    {
        using TempApp app = new(RecordingNavigation.Register);
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();
        Assert.Equal((true, false), (page.IsEnglish, page.IsFrench));
        List<string?> changed = [];
        page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        page.IsFrench = true;
        page.IsEnglish = false;
        await page.LastChange;

        Assert.Equal((false, true), (page.IsEnglish, page.IsFrench));
        Assert.Equal(AppLanguage.French, app.Get<ISettingsService>().Current.Language);
        Assert.Superset(new HashSet<string?> { nameof(page.IsEnglish), nameof(page.IsFrench) }, changed.ToHashSet());
    }

    /// <summary>
    /// A radio button reports false when another one in its group is checked; that must not undo the
    /// other button's choice.
    /// </summary>
    [Fact]
    public async Task UncheckingAButton_ChangesNothing()
    {
        using TempApp app = new(RecordingNavigation.Register);
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        page.IsSystemTheme = false;
        await page.LastChange;

        Assert.Equal(ThemePreference.System, app.Get<ISettingsService>().Current.Theme);
        Assert.False(File.Exists(app.Get<ISettingsService>().SettingsPath));
    }

    /// <summary>
    /// The live path: the page writes the settings, and the application — observing them — repaints in
    /// the chosen variant without a restart.
    /// </summary>
    [Fact]
    public void ChoosingATheme_RepaintsTheApplication()
    {
        using TempApp app = new(RecordingNavigation.Register);
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        fixture.RunAsync(async () =>
        {
            App.ObserveTheme(app.Get<ISettingsService>());

            // The settings raise Changed before the update completes, and the application posts the
            // repaint to the UI thread from there: running the queued jobs applies it.
            page.IsDarkTheme = true;
            await page.LastChange;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ThemeVariant.Dark, Application.Current!.ActualThemeVariant);

            page.IsLightTheme = true;
            await page.LastChange;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ThemeVariant.Light, Application.Current!.ActualThemeVariant);

            page.IsSystemTheme = true;
            await page.LastChange;
            Dispatcher.UIThread.RunJobs();
            Assert.True(
                Application.Current!.ActualThemeVariant == ThemeVariant.Light ||
                Application.Current!.ActualThemeVariant == ThemeVariant.Dark);
            Assert.True(
                Application.Current!.RequestedThemeVariant == ThemeVariant.Default ||
                Application.Current!.RequestedThemeVariant == App.SystemVariant(Application.Current!));
        });
    }

    [Fact]
    public void AChoiceThatCannotBeSaved_AppliesAllTheSame_AndSaysSo()
    {
        using TempApp app = new(services =>
        {
            RecordingNavigation.Register(services);
            services.AddSingleton<INotificationService, RecordingNotifications>();
        });

        fixture.RunAsync(async () =>
        {
            app.BreakSettings();
            RecordingNotifications notifications = (RecordingNotifications)app.Get<INotificationService>();
            SettingsPageViewModel page = app.Get<SettingsPageViewModel>();
            List<string?> changed = [];
            page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            page.IsDarkTheme = true;
            Assert.StartsWith("The preferences could not be saved (", await notifications.WaitForAsync(1), StringComparison.Ordinal);
            Assert.True(page.IsDarkTheme);
            Assert.Contains(nameof(page.IsDarkTheme), changed);

            page.IsSystemTheme = true;
            await notifications.WaitForAsync(2);
            Assert.True(page.IsSystemTheme);

            page.IsFrench = true;
            await notifications.WaitForAsync(3);
            Assert.True(page.IsFrench);
            Assert.Contains(nameof(page.IsFrench), changed);
            Assert.Equal(3, app.Log.Entries.Count(entry => entry.Exception is SettingsNotSavedException));
        });
    }

    [Fact]
    public void ASwitchThatFailsUnexpectedly_IsReportedAndLogged()
    {
        using TempApp app = new(services =>
        {
            RecordingNavigation.Register(services);
            services.AddSingleton<INotificationService, RecordingNotifications>();
        });

        fixture.RunAsync(async () =>
        {
            InvalidOperationException bug = new("Object _x is null.");
            app.RemoteRepository.Bug = bug;
            SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

            page.Database.UseRemote = true;

            Assert.Equal(
                "Something went wrong. The last thing you did may not be complete.",
                await ((RecordingNotifications)app.Get<INotificationService>()).WaitForAsync(1));
            Assert.Same(bug, Assert.Single(app.Log.Entries).Exception);
            Assert.False(page.Database.IsSwitching);
        });
    }

    [Fact]
    public async Task ChoosingTheRemoteDatabase_WithoutAConnection_EmptiesTheListsAndSaysNothing()
    {
        using TempApp app = await StartAsync();
        app.RemoteRepository.Failure = "The remote database is not set up.";
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();
        Assert.False(page.Database.UseRemote);

        page.Database.UseRemote = true;
        await page.Database.LastSwitch;

        Assert.False(page.Database.IsSwitching);
        Assert.Equal(DatabaseKind.Remote, app.Get<ISettingsService>().Current.Database);
        Assert.Empty(app.Get<IActiveListService>().Entries);
        Assert.Empty(Shown(app));
    }

    [Fact]
    public async Task ChoosingAServerThatFails_SaysSoOnce_AndTheListsOnThePhoneComeBack()
    {
        using TempApp app = await StartAsync();
        await SetUpAsync(app);
        app.RemoteRepository.Failure = "The server could not be reached.";
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        page.Database.UseRemote = true;
        await page.Database.LastSwitch;
        Assert.True(page.Database.UseRemote);
        Assert.Equal(["The server could not be reached."], Shown(app));

        page.Database.UseRemote = false;
        await page.Database.LastSwitch;
        Assert.Equal(["Here"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
        Assert.Single(Shown(app));
    }

    [Fact]
    public async Task TheSwitch_IsBusyWhileTheServerIsRead()
    {
        using TempApp app = await StartAsync();
        TaskCompletionSource answer = new();
        app.RemoteRepository.ReadGate = answer.Task;
        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        page.Database.UseRemote = true;
        Assert.True(page.Database.IsSwitching);
        answer.SetResult();
        await page.Database.LastSwitch;

        Assert.False(page.Database.IsSwitching);
        Assert.Equal(["There"], app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task TheChoice_IsThereAfterARestart()
    {
        using TempApp app = await StartAsync();
        await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, TestContext.Current.CancellationToken);

        SettingsPageViewModel page = app.Get<SettingsPageViewModel>();

        Assert.True(page.Database.UseRemote);
        Assert.True(page.Database.LastSwitch.IsCompletedSuccessfully);
    }

    /// <summary>
    /// The About line names the app as the launcher does, with the solution's version — read from
    /// this test assembly, which <c>Directory.Build.props</c> versions like every other, so a release
    /// never has to edit the test.
    /// </summary>
    [Fact]
    public void TheVersionLine_IsTheAppsNameAndTheSolutionsVersion()
    {
        using TempApp app = new(RecordingNavigation.Register);
        string version = typeof(SettingsPageViewModelTests).Assembly.GetName().Version!.ToString(3);

        Assert.Equal("Enigma tasks " + version, app.Get<SettingsPageViewModel>().VersionText);
    }

    [Fact]
    public async Task SetUp_OpensTheRemoteDatabasePage()
    {
        using TempApp app = new(RecordingNavigation.Register);

        await app.Get<SettingsPageViewModel>().Database.RemoteDatabaseCommand.ExecuteAsync(null);

        Assert.Equal([ShellPage.RemoteDatabase], ((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    [Fact]
    public void TheRemoteSummary_FollowsASave()
    {
        using TempApp app = new(RecordingNavigation.Register);

        fixture.RunAsync(async () =>
        {
            SettingsPageViewModel page = app.Get<SettingsPageViewModel>();
            List<string?> changed = [];
            page.Database.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            Assert.Equal("Not set up yet.", page.Database.RemoteSummary);

            await app.Get<IRemoteDatabaseService>().SaveAsync(
                new RemoteDatabaseSettings { Host = "h", Database = "d", Username = "u" },
                "secret");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("u@h/d", page.Database.RemoteSummary);
            Assert.Contains(nameof(DatabaseViewModel.RemoteSummary), changed);
        });
    }

    [Fact]
    public async Task TheGear_OpensTheSettingsPage()
    {
        using TempApp app = new(RecordingNavigation.Register);

        await app.Get<INavigationService>().PushAsync(ShellPage.Settings, TestContext.Current.CancellationToken);

        Assert.Equal([ShellPage.Settings], ((RecordingNavigation)app.Get<INavigationService>()).Pushed);
    }

    /// <summary>
    /// Starts with one list in each database, and the one on the phone read.
    /// </summary>
    private static async Task<TempApp> StartAsync()
    {
        TempApp app = new(services =>
        {
            RecordingNavigation.Register(services);
            services.AddSingleton<INotificationService, RecordingNotifications>();
        });
        await app.Get<IWorkspaceStore>().CreateAsync("Here");
        await app.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"));
        await app.Get<IActiveListService>().ReloadAsync();

        return app;
    }

    private static Task SetUpAsync(TempApp app)
        => app.Get<IRemoteDatabaseService>().SaveAsync(
            new RemoteDatabaseSettings { ProfileName = "Jo", Host = "h", Database = "d", Username = "u" },
            "secret");

    private static List<string> Shown(TempApp app) => ((RecordingNotifications)app.Get<INotificationService>()).Shown;
}
