using System;
using System.IO;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Desktop;

/// <summary>
/// Where the application keeps its data when nothing says otherwise.
/// </summary>
/// <remarks>
/// <c>ApplicationData</c> is <c>%APPDATA%</c> on Windows and <c>~/.config</c> on Linux — the
/// place a user's own files are expected to survive an uninstall and to be picked up by a
/// backup.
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
    /// Gets the database the lists are in.
    /// </summary>
    public static string DatabaseFile => Path.Combine(DataFolder, "tasks.db");

    /// <summary>
    /// Gets the folder version 1 kept its list files in by default.
    /// </summary>
    public static string LegacyListsFolder => Path.Combine(DataFolder, "lists");

    /// <summary>
    /// Gets the settings file.
    /// </summary>
    public static string SettingsFile => Path.Combine(DataFolder, "settings.json");

    /// <summary>
    /// Gets the default locations as one value, which is what the container is given.
    /// </summary>
    /// <returns>The default locations.</returns>
    public static DataLocation Defaults() => new(SettingsFile, DatabaseFile, LegacyListsFolder);
}
