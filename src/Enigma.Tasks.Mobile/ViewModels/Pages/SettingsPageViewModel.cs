using System;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Settings page: the theme, which database the lists are in, and which version this is.
/// </summary>
/// <remarks>
/// <see cref="Theme"/> is the single source of truth; the three <c>Is…Theme</c> properties are its
/// projections for the three radio buttons. Choosing one writes the settings file, and the application
/// re-themes on the settings' <c>Changed</c> event — so the switch is live and survives a restart
/// through one path.
/// </remarks>
public sealed class SettingsPageViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly IDatabaseSwitcher _switcher;
    private readonly INotificationService _notifications;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Where the theme and the language are remembered.</param>
    /// <param name="navigation">Opens the Remote database page.</param>
    /// <param name="switcher">Says which database is in use, and changes it.</param>
    /// <param name="notifications">Where a database that cannot be read is reported.</param>
    /// <param name="backup">The backup commands.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public SettingsPageViewModel(
        ISettingsService settings,
        INavigationService navigation,
        IDatabaseSwitcher switcher,
        INotificationService notifications,
        BackupViewModel backup,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(background);

        _settings = settings;
        _background = background;
        _switcher = switcher;
        _notifications = notifications;
        Backup = backup;
        UseRemote = IsRemoteInUse;

        RemoteDatabaseCommand = new AsyncRelayCommand(() => navigation.PushAsync(ShellPage.RemoteDatabase));

        // Changed is raised on whichever thread wrote the file.
        _settings.Changed += (_, _) => Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(RemoteSummary)));
    }

    /// <summary>
    /// Gets the theme the application paints in, as saved.
    /// </summary>
    public ThemePreference Theme => _settings.Current.Theme;

    /// <summary>
    /// Gets or sets a value indicating whether the application follows the phone's dark mode.
    /// </summary>
    /// <remarks>
    /// Setting <see langword="false"/> does nothing: that is what a radio button reports when another one
    /// in its group is checked, and that other button's own property makes the change.
    /// </remarks>
    public bool IsSystemTheme
    {
        get => Theme == ThemePreference.System;
        set => Choose(value, ThemePreference.System);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the application is always light.
    /// </summary>
    public bool IsLightTheme
    {
        get => Theme == ThemePreference.Light;
        set => Choose(value, ThemePreference.Light);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the application is always dark.
    /// </summary>
    public bool IsDarkTheme
    {
        get => Theme == ThemePreference.Dark;
        set => Choose(value, ThemePreference.Dark);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the application is in English.
    /// </summary>
    public bool IsEnglish
    {
        get => _settings.Current.Language == AppLanguage.English;
        set => Choose(value, AppLanguage.English);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the application is in French.
    /// </summary>
    public bool IsFrench
    {
        get => _settings.Current.Language == AppLanguage.French;
        set => Choose(value, AppLanguage.French);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the lists are in the remote database. Setting it takes effect
    /// at once, connection or not: the way to the form that would repair the connection is only shown while
    /// it is on.
    /// </summary>
    public bool UseRemote
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && value != IsRemoteInUse)
            {
                LastSwitch = SwitchAsync(value ? DatabaseKind.Remote : DatabaseKind.Local);
                _background.Watch(LastSwitch);
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the other database is being read.
    /// </summary>
    public bool IsSwitching { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets which remote connection is saved, if any.
    /// </summary>
    public string RemoteSummary => _settings.Current.RemoteDatabase is { } remote
        ? RemoteDatabasePageViewModel.Summarise(remote)
        : Strings.RemoteNotSetUp;

    /// <summary>
    /// Gets the backup commands, which work on the database in use.
    /// </summary>
    public BackupViewModel Backup { get; }

    /// <summary>Gets the command that opens the Remote database page.</summary>
    public AsyncRelayCommand RemoteDatabaseCommand { get; }

    /// <summary>
    /// Gets the version line.
    /// </summary>
    public string VersionText => string.Format(
        CultureInfo.CurrentCulture,
        Strings.VersionLine,
        typeof(SettingsPageViewModel).Assembly.GetName().Version?.ToString(3) ?? "?");

    /// <summary>
    /// Gets the task of the last change of theme or language, so a caller — a test — can wait for the file to be
    /// written.
    /// </summary>
    internal Task LastChange { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Gets the change of database that was started last, which a property setter cannot wait for.
    /// </summary>
    internal Task LastSwitch { get; private set; } = Task.CompletedTask;

    private bool IsRemoteInUse => _switcher.Current == DatabaseKind.Remote;

    private async Task SwitchAsync(DatabaseKind kind)
    {
        IsSwitching = true;

        try
        {
            string? problem = await _switcher.UseAsync(kind);

            // Without a connection yet, the page already says that it is not set up.
            if (problem is not null && (kind == DatabaseKind.Local || _settings.Current.RemoteDatabase is not null))
            {
                _notifications.Show(problem);
            }
        }
        finally
        {
            IsSwitching = false;
        }
    }

    private void Choose(bool selected, ThemePreference theme)
    {
        if (!selected || Theme == theme)
        {
            return;
        }

        LastChange = ChooseAsync(theme);
        _background.Watch(LastChange);
    }

    private void Choose(bool selected, AppLanguage language)
    {
        if (!selected || _settings.Current.Language == language)
        {
            return;
        }

        LastChange = ChooseAsync(language);
        _background.Watch(LastChange);
    }

    // The pages are built again once the settings have changed: see App.
    private async Task ChooseAsync(AppLanguage language)
    {
        try
        {
            await _settings.UpdateAsync(settings => settings with { Language = language });
        }
        finally
        {
            // The choice applies even when it could not be saved.
            OnPropertyChanged(nameof(IsEnglish));
            OnPropertyChanged(nameof(IsFrench));
        }
    }

    private async Task ChooseAsync(ThemePreference theme)
    {
        try
        {
            await _settings.UpdateAsync(settings => settings with { Theme = theme });
        }
        finally
        {
            // The choice applies even when it could not be saved.
            OnPropertyChanged(nameof(Theme));
            OnPropertyChanged(nameof(IsSystemTheme));
            OnPropertyChanged(nameof(IsLightTheme));
            OnPropertyChanged(nameof(IsDarkTheme));
        }
    }
}
