using System;
using System.Collections.Generic;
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
/// The preferences: how the application looks, where the lists live, and what the files are.
/// </summary>
public sealed class SettingsPageViewModel : PageViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IFilePicker _picker;
    private readonly IListActions _actions;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <param name="picker">Asks for the new workspace folder.</param>
    /// <param name="actions">Re-reads the lists after the folder changes, and shows it.</param>
    public SettingsPageViewModel(ISettingsService settings, IFilePicker picker, IListActions actions)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(actions);

        _settings = settings;
        _picker = picker;
        _actions = actions;

        ChangeWorkspaceCommand = new AsyncRelayCommand(ChangeWorkspaceAsync);
        RevealFolderCommand = new RelayCommand(_actions.RevealWorkspace);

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
    /// Gets the folder the lists live in.
    /// </summary>
    public string WorkspacePath => _actions.WorkspacePath;

    /// <summary>
    /// Gets the file the preferences are kept in.
    /// </summary>
    public string SettingsPath => _settings.SettingsPath;

    /// <summary>
    /// Gets the application's version, for the about card.
    /// </summary>
    public string Version
        => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    /// <summary>Gets the command that picks another workspace folder.</summary>
    public AsyncRelayCommand ChangeWorkspaceCommand { get; }

    /// <summary>Gets the command that shows the workspace folder in the file manager.</summary>
    public RelayCommand RevealFolderCommand { get; }

    private async Task ChangeWorkspaceAsync()
    {
        string? folder = await _picker.PickFolderAsync(Strings.ChooseFolderTitle, WorkspacePath);

        if (string.IsNullOrWhiteSpace(folder) || folder == WorkspacePath)
        {
            return;
        }

        await _settings.UpdateAsync(settings => settings with { WorkspacePath = folder, LastListFile = null });

        // The store reads its folder from the settings on every call, so re-reading is all it
        // takes for the whole application to be looking at the new one.
        await _actions.RefreshAsync();
    }

    private void OnSettingsChanged()
    {
        OnPropertyChanged(nameof(SelectedTheme));
        OnPropertyChanged(nameof(WorkspacePath));
    }
}
