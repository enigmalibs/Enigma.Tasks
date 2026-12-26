using System;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Resources;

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
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Where the theme and the language are remembered.</param>
    /// <param name="database">Which database the lists are in.</param>
    /// <param name="backup">The backup commands.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public SettingsPageViewModel(
        ISettingsService settings,
        DatabaseViewModel database,
        BackupViewModel backup,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(background);

        _settings = settings;
        _background = background;
        Database = database;
        Backup = backup;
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
    /// Gets which database the lists are in, and the way to the remote one's form.
    /// </summary>
    public DatabaseViewModel Database { get; }

    /// <summary>
    /// Gets the backup commands, which work on the database in use.
    /// </summary>
    public BackupViewModel Backup { get; }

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
