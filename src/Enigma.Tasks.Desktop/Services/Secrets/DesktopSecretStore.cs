using System;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Desktop.Services.Secrets;

/// <summary>
/// Chooses the protected storage of the system the application runs on.
/// </summary>
public static class DesktopSecretStore
{
    /// <summary>
    /// Creates the store for this system.
    /// </summary>
    /// <param name="location">Where the application keeps its data.</param>
    /// <param name="runner">What runs the keyring's command on Linux.</param>
    /// <returns>The store; one that keeps nothing where no protected storage is supported.</returns>
    public static ISecretStore Create(DataLocation location, ICommandRunner runner)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(runner);

        if (OperatingSystem.IsWindows())
        {
            return new FileSecretStore(location.SecretsPath, new DpapiSecretProtector());
        }

        return OperatingSystem.IsLinux() ? new SecretToolSecretStore(runner) : new NoSecretStore();
    }
}
