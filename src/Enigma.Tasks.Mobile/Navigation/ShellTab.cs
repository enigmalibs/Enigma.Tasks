namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// The tabs of the bar at the bottom of the screen, in their order. Each has a navigation stack of its own.
/// </summary>
public enum ShellTab
{
    /// <summary>
    /// The lists, the open one, and the pages that build one from a catalog.
    /// </summary>
    Lists,

    /// <summary>
    /// The catalogs, and the open one.
    /// </summary>
    Catalogs,

    /// <summary>
    /// The settings, and the connection to a remote database.
    /// </summary>
    Settings,
}
