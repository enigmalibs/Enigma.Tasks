namespace Enigma.Tasks.Desktop.Navigation;

/// <summary>
/// The pages the navigation rail offers.
/// </summary>
public enum ShellPage
{
    /// <summary>Every list in the workspace, the open one, and everything that reads or writes a file.</summary>
    Lists,

    /// <summary>Every catalog, and the open one's editor.</summary>
    Catalogs,

    /// <summary>Picks items in a catalog. Reached from another page, not from the rail.</summary>
    PickItems,

    /// <summary>Preferences.</summary>
    Settings,
}
