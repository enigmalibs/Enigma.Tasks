namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// The pages the application navigates between.
/// </summary>
public enum ShellPage
{
    /// <summary>
    /// Every list on the phone — the first page of the Lists tab.
    /// </summary>
    Lists,

    /// <summary>
    /// The open list's categories and items.
    /// </summary>
    Checklist,

    /// <summary>
    /// The theme, the storage summary and the version — the first page of the Settings tab.
    /// </summary>
    Settings,

    /// <summary>
    /// Every catalog on the phone — the first page of the Catalogs tab.
    /// </summary>
    Catalogs,

    /// <summary>
    /// The open catalog's categories and items, always in the editing layout.
    /// </summary>
    Catalog,

    /// <summary>
    /// The catalogs to pick items from, at the start of a pick session.
    /// </summary>
    ChooseCatalog,

    /// <summary>
    /// The chosen catalog's items, to pick from.
    /// </summary>
    PickItems,

    /// <summary>
    /// The connection to a remote database.
    /// </summary>
    RemoteDatabase,
}
