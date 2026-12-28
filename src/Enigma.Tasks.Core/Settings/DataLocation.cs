using System.IO;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Where an installation keeps its data.
/// </summary>
/// <param name="SettingsPath">The settings file.</param>
/// <param name="DatabasePath">The database the lists and catalogs are in.</param>
/// <param name="LegacyListsPath">
/// Where earlier versions kept one JSON file per list, unless their settings say otherwise.
/// </param>
/// <remarks>
/// Injected rather than worked out where it is needed: each application keeps its data in its own
/// place, and a test can put a whole installation in a temporary folder.
/// </remarks>
public sealed record DataLocation(string SettingsPath, string DatabasePath, string LegacyListsPath)
{
    /// <summary>
    /// Gets where earlier versions kept one JSON file per catalog, for the application that had them.
    /// </summary>
    public string? LegacyCatalogsPath { get; init; }

    /// <summary>
    /// Gets the copy of the remote database's lists, beside the database of those of this device.
    /// </summary>
    public string ServerCopyPath => Path.Combine(Path.GetDirectoryName(DatabasePath) ?? "", "remote.db");

    /// <summary>
    /// Gets the folder of the encrypted secrets, beside the settings file.
    /// </summary>
    public string SecretsPath => Path.Combine(Path.GetDirectoryName(SettingsPath) ?? "", "secrets");

    /// <summary>
    /// Gets the file the application logs its failures to, for the application that keeps one.
    /// </summary>
    public string LogPath => Path.Combine(Path.GetDirectoryName(SettingsPath) ?? "", "logs", "enigma-tasks.log");
}
