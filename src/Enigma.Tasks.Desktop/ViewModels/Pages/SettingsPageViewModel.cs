using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One theme the application can be painted in, with the word the user reads for it.
/// </summary>
/// <param name="Label">What it is called.</param>
/// <param name="Value">What it means.</param>
public sealed record ThemeOption(string Label, ThemePreference Value);

/// <summary>
/// A language and what to call it.
/// </summary>
/// <param name="Label">What the user reads.</param>
/// <param name="Value">The setting it stands for.</param>
public sealed record LanguageOption(string Label, AppLanguage Value);

/// <summary>
/// The preferences: how the application looks, where the lists are kept, and what the files are.
/// </summary>
public sealed class SettingsPageViewModel : PageViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly DataLocation _location;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <param name="location">Where the local database is.</param>
    /// <param name="database">The database card.</param>
    /// <param name="backup">The same card's backup commands.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public SettingsPageViewModel(
        ISettingsService settings,
        DataLocation location,
        DatabaseViewModel database,
        BackupViewModel backup,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(background);

        _settings = settings;
        _background = background;
        _location = location;
        Database = database;
        Backup = backup;

        // Changed is raised wherever the settings file finished being written, which is a
        // thread-pool thread; a binding may only be told about a change from the UI thread.
        _settings.Changed += (_, _) => Dispatcher.UIThread.Post(OnSettingsChanged);
    }

    /// <summary>
    /// Gets the three themes on offer, named in the current language.
    /// </summary>
    public IReadOnlyList<ThemeOption> Themes =>
    [
        new ThemeOption(Strings.ThemeSystem, ThemePreference.System),
        new ThemeOption(Strings.ThemeDark, ThemePreference.Dark),
        new ThemeOption(Strings.ThemeLight, ThemePreference.Light),
    ];

    /// <summary>
    /// Gets or sets the theme the application paints in. Setting it applies it at once, through
    /// the settings service the application listens to.
    /// </summary>
    public ThemeOption SelectedTheme
    {
        get => Themes.FirstOrDefault(option => option.Value == _settings.Current.Theme) ?? Themes[1];
        set
        {
            if (value is not null && value.Value != _settings.Current.Theme)
            {
                _background.Watch(_settings.UpdateAsync(settings => settings with { Theme = value.Value }));
            }
        }
    }

    /// <summary>
    /// Gets the languages on offer, each named in itself.
    /// </summary>
    public IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new LanguageOption(Strings.English, AppLanguage.English),
        new LanguageOption(Strings.French, AppLanguage.French),
    ];

    /// <summary>
    /// Gets or sets the application's language. Setting it changes everything on screen at once, through the
    /// settings service the application listens to.
    /// </summary>
    public LanguageOption SelectedLanguage
    {
        get => Languages.FirstOrDefault(option => option.Value == _settings.Current.Language) ?? Languages[0];
        set
        {
            if (value is not null && value.Value != _settings.Current.Language)
            {
                _background.Watch(_settings.UpdateAsync(settings => settings with { Language = value.Value }));
            }
        }
    }

    /// <summary>
    /// Gets the local database's file. The page shows it, because data the user cannot find is data they
    /// cannot back up.
    /// </summary>
    public string DatabasePath => _location.DatabasePath;

    /// <summary>
    /// Gets the file the preferences are kept in.
    /// </summary>
    public string SettingsPath => _settings.SettingsPath;

    /// <summary>
    /// Gets the database card.
    /// </summary>
    public DatabaseViewModel Database { get; }

    /// <summary>
    /// Gets the backup commands of the database card.
    /// </summary>
    public BackupViewModel Backup { get; }

    /// <summary>
    /// Gets the application's version, for the about card.
    /// </summary>
    public string Version
        => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    /// <inheritdoc />
    public override Task<bool> OnDisappearingAsync()
    {
        Database.TestCommand.Cancel();
        Database.ForgetTypedSecrets();

        return base.OnDisappearingAsync();
    }

    private void OnSettingsChanged()
    {
        OnPropertyChanged(nameof(SelectedTheme));
        OnPropertyChanged(nameof(SelectedLanguage));
    }
}
