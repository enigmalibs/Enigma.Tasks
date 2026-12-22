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
/// Injected rather than read from <see cref="AppPaths"/> where it is needed: each application keeps its
/// data in its own place, and a test can put a whole installation in a temporary folder.
/// </remarks>
public sealed record DataLocation(string SettingsPath, string DatabasePath, string LegacyListsPath);
