namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Which database the lists are read from and written to.
/// </summary>
public enum DatabaseKind
{
    /// <summary>
    /// The file on this device.
    /// </summary>
    Local,

    /// <summary>
    /// The PostgreSQL server of <see cref="AppSettings.RemoteDatabase"/>.
    /// </summary>
    Remote,
}
