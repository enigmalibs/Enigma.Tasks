namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Where the settings file is, and where the lists go when the settings do not say.
/// </summary>
/// <param name="SettingsPath">The settings file.</param>
/// <param name="DefaultWorkspacePath">The workspace folder to use when none has been chosen.</param>
/// <remarks>
/// Injected rather than read from <see cref="AppPaths"/> inside the service, so a test can put
/// a whole installation in a temporary folder.
/// </remarks>
public sealed record SettingsLocation(string SettingsPath, string DefaultWorkspacePath);
