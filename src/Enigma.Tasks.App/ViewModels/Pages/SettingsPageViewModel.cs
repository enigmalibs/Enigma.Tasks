using System;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.App.ViewModels.Pages;

/// <summary>
/// The preferences page.
/// </summary>
public sealed class SettingsPageViewModel : PageViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IWorkspaceStore _workspace;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <param name="workspace">The folder the lists live in.</param>
    public SettingsPageViewModel(ISettingsService settings, IWorkspaceStore workspace)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(workspace);

        _settings = settings;
        _workspace = workspace;
        _settings.Changed += (_, _) => OnSettingsChanged();
    }

    /// <summary>
    /// Gets the theme the application paints in.
    /// </summary>
    public ThemePreference Theme => _settings.Current.Theme;

    /// <summary>
    /// Gets the folder the lists live in.
    /// </summary>
    public string WorkspacePath => _workspace.RootPath;

    /// <summary>
    /// Gets the file the preferences are kept in.
    /// </summary>
    public string SettingsPath => _settings.SettingsPath;

    private void OnSettingsChanged()
    {
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(WorkspacePath));
    }
}
