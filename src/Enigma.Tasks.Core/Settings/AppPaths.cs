using System;
using System.IO;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Where the application keeps its data when nothing says otherwise.
/// </summary>
/// <remarks>
/// <c>ApplicationData</c> is <c>%APPDATA%</c> on Windows and <c>~/.config</c> on Linux — the
/// place a user's own files are expected to survive an uninstall and to be picked up by a
/// backup. The lists sit in a plain sub-folder so the folder can be pointed at a synced drive
/// and keep working.
/// </remarks>
public static class AppPaths
{
    /// <summary>
    /// The folder name everything of this application's goes under.
    /// </summary>
    public const string FolderName = "Enigma.Tasks";

    /// <summary>
    /// Gets the application's data folder.
    /// </summary>
    public static string DataFolder
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), FolderName);

    /// <summary>
    /// Gets the folder the lists live in by default.
    /// </summary>
    public static string DefaultWorkspaceFolder => Path.Combine(DataFolder, "lists");

    /// <summary>
    /// Gets the settings file.
    /// </summary>
    public static string SettingsFile => Path.Combine(DataFolder, "settings.json");

    /// <summary>
    /// Gets the default locations as one value, which is what the container hands the settings
    /// service.
    /// </summary>
    /// <returns>The default locations.</returns>
    public static SettingsLocation Defaults() => new(SettingsFile, DefaultWorkspaceFolder);
}
