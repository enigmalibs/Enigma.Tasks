using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One theme the application can be painted in, with the word the user reads for it.
/// </summary>
/// <param name="Label">What it is called.</param>
/// <param name="Value">What it means.</param>
public sealed record ThemeOption(string Label, ThemePreference Value);

/// <summary>
/// The preferences: how the application looks, where the lists are kept, and what the files are.
/// </summary>
public sealed class SettingsPageViewModel : PageViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly DataLocation _location;
    private readonly ISystemInterop _system;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <param name="location">Where the database is.</param>
    /// <param name="system">Opens the folder it is in.</param>
    /// <param name="remote">The remote database card.</param>
    public SettingsPageViewModel(
        ISettingsService settings,
        DataLocation location,
        ISystemInterop system,
        RemoteDatabaseViewModel remote)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(remote);

        _settings = settings;
        _location = location;
        _system = system;
        Remote = remote;

        RevealFolderCommand = new RelayCommand(OnRevealFolder);

        // Changed is raised wherever the settings file finished being written, which is a
        // thread-pool thread; a binding may only be told about a change from the UI thread.
        _settings.Changed += (_, _) => Dispatcher.UIThread.Post(OnSettingsChanged);
    }

    /// <summary>
    /// Gets the three themes on offer.
    /// </summary>
    public IReadOnlyList<ThemeOption> Themes { get; } =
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
                _ = _settings.UpdateAsync(settings => settings with { Theme = value.Value });
            }
        }
    }

    /// <summary>
    /// Gets the database the lists are in. The page shows it, because data the user cannot find is data
    /// they cannot back up.
    /// </summary>
    public string DatabasePath => _location.DatabasePath;

    /// <summary>
    /// Gets the file the preferences are kept in.
    /// </summary>
    public string SettingsPath => _settings.SettingsPath;

    /// <summary>
    /// Gets the form of the remote database card.
    /// </summary>
    public RemoteDatabaseViewModel Remote { get; }

    /// <summary>
    /// Gets the application's version, for the about card.
    /// </summary>
    public string Version
        => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    /// <summary>Gets the command that shows the database's folder in the file manager.</summary>
    public RelayCommand RevealFolderCommand { get; }

    /// <inheritdoc />
    public override Task<bool> OnDisappearingAsync()
    {
        Remote.ForgetTypedSecrets();

        return base.OnDisappearingAsync();
    }

    private void OnRevealFolder()
    {
        if (Path.GetDirectoryName(DatabasePath) is { Length: > 0 } folder)
        {
            _system.OpenFolder(folder);
        }
    }

    private void OnSettingsChanged() => OnPropertyChanged(nameof(SelectedTheme));
}
