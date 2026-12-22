using System;
using System.IO;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Mobile;

/// <summary>
/// Where the application keeps its data on the device.
/// </summary>
/// <remarks>
/// <c>LocalApplicationData</c> is the application's private storage on Android — readable by this
/// application only, removed with it, and needing no permission — and <c>~/.local/share</c> on a
/// Linux development machine. The folder is private, so the system file picker is how a list leaves
/// the phone.
/// </remarks>
public static class AppPaths
{
    /// <summary>
    /// The folder name everything of this application's goes under.
    /// </summary>
    /// <remarks>
    /// The name the application had before it joined this repository. An update installs over that
    /// version and finds its data here, so it never changes.
    /// </remarks>
    public const string FolderName = "Enigma.MobileTasks";

    /// <summary>
    /// Gets the application's data folder.
    /// </summary>
    public static string DataFolder
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName);

    /// <summary>
    /// Gets the database the lists and catalogs are in.
    /// </summary>
    public static string DatabaseFile => Path.Combine(DataFolder, "tasks.db");

    /// <summary>
    /// Gets the folder earlier versions kept one file per list in.
    /// </summary>
    public static string LegacyListsFolder => Path.Combine(DataFolder, "lists");

    /// <summary>
    /// Gets the folder earlier versions kept one file per catalog in.
    /// </summary>
    public static string LegacyCatalogsFolder => Path.Combine(DataFolder, "catalogs");

    /// <summary>
    /// Gets the settings file.
    /// </summary>
    public static string SettingsFile => Path.Combine(DataFolder, "settings.json");

    /// <summary>
    /// Gets the locations as one value, which is what the container is given.
    /// </summary>
    /// <returns>The locations.</returns>
    public static DataLocation Defaults() => new(SettingsFile, DatabaseFile, LegacyListsFolder)
    {
        LegacyCatalogsPath = LegacyCatalogsFolder,
    };
}
