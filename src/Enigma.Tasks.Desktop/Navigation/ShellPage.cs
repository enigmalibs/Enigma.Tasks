namespace Enigma.Tasks.Desktop.Navigation;

/// <summary>
/// The pages the navigation rail offers.
/// </summary>
public enum ShellPage
{
    /// <summary>The open list, ticked off and edited.</summary>
    Checklist,

    /// <summary>Every list in the workspace, and everything that reads or writes a file.</summary>
    Lists,

    /// <summary>Every catalog, and the open one's editor.</summary>
    Catalogs,

    /// <summary>Picks items in a catalog. Reached from another page, not from the rail.</summary>
    PickItems,

    /// <summary>Preferences.</summary>
    Settings,
}
