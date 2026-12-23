namespace Enigma.Tasks.Desktop.Resources;

/// <summary>
/// Every word the application shows, in one place.
/// </summary>
/// <remarks>
/// The interface is English. Keeping the strings together rather than scattered through the XAML
/// is what made changing that a one-file decision rather than a rewrite — the same choice the web
/// app made with its <c>STRINGS</c> object, and the reason this file still exists.
/// </remarks>
public static class Strings
{
    /// <summary>The application's name.</summary>
    public const string AppName = "Lists";

    /* ------------------------------------------------------------------ navigation */

    /// <summary>The rail entry for the open list.</summary>
    public const string PageChecklist = "Checklist";

    /// <summary>The rail entry for the library.</summary>
    public const string PageLists = "Lists";

    /// <summary>The rail entry for the preferences.</summary>
    public const string PageSettings = "Settings";

    /* ----------------------------------------------------------------------- lists */

    /// <summary>Title of the library page.</summary>
    public const string ListsTitle = "My lists";

    /// <summary>What the library page says when there is no list.</summary>
    public const string ListsEmptyTitle = "No lists yet";

    /// <summary>What to do about it.</summary>
    public const string ListsEmptyHint =
        "Create a list, or open a file saved from the web app.";

    /// <summary>The name a new list gets.</summary>
    public const string NewListName = "New list";

    /* ------------------------------------------------------------------- checklist */

    /// <summary>What the checklist page says when no list is open.</summary>
    public const string NoListTitle = "No list open";

    /// <summary>What to do about it.</summary>
    public const string NoListHint = "Pick a list under \"Lists\", or create one.";

    /// <summary>Label of the command that ticks everything.</summary>
    public const string CheckAll = "Tick everything";

    /// <summary>Label of the command that unticks everything — the one that reuses a list.</summary>
    public const string UncheckAll = "Untick everything";

    /// <summary>Label of the control that folds a category.</summary>
    public const string Collapse = "Collapse";

    /// <summary>Label of the control that unfolds a category.</summary>
    public const string Expand = "Expand";

    /// <summary>Label of the menu holding a category's actions.</summary>
    public const string CategoryActions = "Category actions";

    /// <summary>What an empty category says.</summary>
    public const string EmptyCategory = "This category is empty.";

    /// <summary>Title of the empty-list state.</summary>
    public const string EmptyListTitle = "Empty list";

    /// <summary>What to do about an empty list.</summary>
    public const string EmptyListHint = "Add a first category to get started.";

    /* ------------------------------------------------------------------ edit mode */

    /// <summary>Label of the control that turns editing on.</summary>
    public const string EditOn = "Edit the list";

    /// <summary>Label of the control that turns editing off.</summary>
    public const string EditOff = "Finish editing";

    /// <summary>Label of the command that undoes the last deletion.</summary>
    public const string Undo = "Undo the deletion";

    /// <summary>Label of the command that adds a category.</summary>
    public const string AddCategory = "Add a category";

    /// <summary>Label of the command that adds an item.</summary>
    public const string AddItem = "Add an item";

    /// <summary>Placeholder of the quick-add box.</summary>
    public const string AddItemPlaceholder = "Add an item…";

    /// <summary>Label of the command that renames the list.</summary>
    public const string RenameList = "Rename the list";

    /// <summary>Label of the command that renames a category.</summary>
    public const string RenameCategory = "Rename the category";

    /// <summary>Label of the command that renames an item.</summary>
    public const string RenameItem = "Rename the item";

    /// <summary>Label of the command that deletes a category.</summary>
    public const string DeleteCategory = "Delete the category";

    /// <summary>Label of the command that deletes an item.</summary>
    public const string DeleteItem = "Delete the item";

    /// <summary>Tooltip of an item's drag handle.</summary>
    public const string DragItem = "Move the item (drag), or use the arrows";

    /// <summary>Tooltip of a category's drag handle.</summary>
    public const string DragCategory = "Move the category (drag), or use the arrows";

    /// <summary>Label of the command that moves something up.</summary>
    public const string MoveUp = "Move up";

    /// <summary>Label of the command that moves something down.</summary>
    public const string MoveDown = "Move down";

    /// <summary>Title of the category delete confirmation.</summary>
    public const string ConfirmDeleteCategoryTitle = "Delete this category?";

    /// <summary>Title of the notification announcing a deletion.</summary>
    public const string DeletedTitle = "Deleted";

    /// <summary>The name a new category gets.</summary>
    public const string NewCategoryName = "New category";

    /* -------------------------------------------------------------------- settings */

    /// <summary>Title of the preferences page.</summary>
    public const string SettingsTitle = "Settings";


    /* --------------------------------------------------------------- file actions */

    /// <summary>Label of the command that creates a list.</summary>
    public const string NewList = "New list";

    /// <summary>Label of the command that reads a list from a file.</summary>
    /// <remarks>
    /// "Import", not "open": the command does not show a file, it copies one into the
    /// lists. The glyph beside it says the same thing.
    /// </remarks>
    public const string ImportFile = "Import a file…";

    /// <summary>Label of the command that reads the lists again from the database.</summary>
    public const string Refresh = "Refresh";

    /// <summary>Title of the import dialog.</summary>
    public const string ImportFileTitle = "Import a file";

    /// <summary>Label of the command that reads a pasted list.</summary>
    public const string PasteList = "Paste a list…";

    /// <summary>Label of the command that shows the database's folder.</summary>
    public const string RevealFolder = "Open the folder";

    /// <summary>Label of the command that opens a list.</summary>
    public const string Open = "Open";

    /// <summary>Label of the command that copies a list.</summary>
    public const string Duplicate = "Duplicate";

    /// <summary>Label of the command that renames a list.</summary>
    public const string Rename = "Rename…";

    /// <summary>Label of the command that writes a list as JSON.</summary>
    public const string ExportJson = "Export as JSON…";

    /// <summary>Label of the command that writes a list as Markdown.</summary>
    public const string ExportMarkdown = "Export as Markdown…";

    /// <summary>Title of the JSON export dialog.</summary>
    public const string ExportJsonTitle = "Export as JSON";

    /// <summary>Title of the Markdown export dialog.</summary>
    public const string ExportMarkdownTitle = "Export as Markdown";

    /// <summary>Label of the command that deletes a list.</summary>
    public const string Delete = "Delete…";

    /// <summary>Label of the menu holding a list's actions.</summary>
    public const string ListActions = "List actions";

    /* --------------------------------------------------------------- file filters */

    /// <summary>The picker entry covering both formats.</summary>
    public const string FileTypeLists = "Lists (JSON or Markdown)";

    /// <summary>The picker entry for the application's own format.</summary>
    public const string FileTypeJson = "JSON list";

    /// <summary>The picker entry for Markdown.</summary>
    public const string FileTypeMarkdown = "Markdown list";

    /* -------------------------------------------------------------------- dialogs */

    /// <summary>Title of the rename dialog.</summary>
    public const string RenameListTitle = "Rename the list";

    /// <summary>Title of the paste dialog.</summary>
    public const string PasteTitle = "Paste a list";

    /// <summary>What the paste dialog explains.</summary>
    public const string PasteHint =
        "Paste a list written in Markdown — \"# Title\", \"## Category\", " +
        "\"- [ ] item\" — or the contents of one of the application's JSON files.";

    /// <summary>Placeholder of the paste box.</summary>
    public const string PastePlaceholder = "# My list\n\n## A category\n\n- [ ] An item";

    /// <summary>Title of the delete confirmation.</summary>
    public const string ConfirmDeleteListTitle = "Delete this list?";

    /// <summary>Label of the button that confirms a deletion.</summary>
    public const string ConfirmDelete = "Delete";

    /// <summary>Label of the button that cancels.</summary>
    public const string Cancel = "Cancel";

    /// <summary>Label of the button that confirms.</summary>
    public const string Ok = "OK";

    /// <summary>Label of the button that imports.</summary>
    public const string Import = "Import";

    /* ---------------------------------------------------------------- notifications */

    /// <summary>Title of a notification announcing something went well.</summary>
    public const string DoneTitle = "Done";

    /// <summary>Title of a notification announcing a file could not be read.</summary>
    public const string ImportFailedTitle = "Import failed";

    /// <summary>Title of a notification announcing a file could not be written.</summary>
    public const string ExportFailedTitle = "Export failed";

    /// <summary>Title of a notification announcing a list could not be deleted.</summary>
    public const string DeleteFailedTitle = "Delete failed";

    /// <summary>Header of the theme card.</summary>
    public const string ThemeHeader = "Theme";

    /// <summary>Description of the theme card.</summary>
    public const string ThemeDescription = "Light, dark, or the system's.";

    /// <summary>Label of the theme that follows the operating system.</summary>
    public const string ThemeSystem = "System";

    /// <summary>Label of the dark theme.</summary>
    public const string ThemeDark = "Dark";

    /// <summary>Label of the light theme.</summary>
    public const string ThemeLight = "Light";

    /// <summary>Header of the database card.</summary>
    public const string DatabaseHeader = "Your lists";

    /// <summary>Description of the database card.</summary>
    public const string DatabaseDescription =
        "All your lists and catalogs are in this one database file. To back them up, copy it while the application " +
        "is closed; to take one list elsewhere, export it.";

    /// <summary>Header of the preferences-file card.</summary>
    public const string SettingsFileHeader = "Preferences file";

    /// <summary>Header of the about card.</summary>
    public const string AboutHeader = "About";

    /// <summary>Header of the format card.</summary>
    public const string FormatHeader = "File format";

    /// <summary>Description of the format card.</summary>
    public const string FormatDescription =
        "Lists are exported in the Listes web app's own JSON format (schemaVersion 1), byte for " +
        "byte: a file written here opens there, and the other way round. Import and export also " +
        "accept Markdown — \"# Title / ## Category / - [ ] item\".";

    /* ---------------------------------------------------------------------- errors */

    /// <summary>Title of the notification shown when an earlier version's files could not be imported.</summary>
    public const string WorkspaceProblemTitle = "Unreadable files";

    /// <summary>Title of the notification shown when the lists could not be read at all.</summary>
    public const string LoadFailedTitle = "Your lists could not be read";

    /// <summary>Title of the notification shown when a list could not be written.</summary>
    public const string SaveFailedTitle = "Save failed";

    /// <summary>Title of the notification shown when a list was changed by somebody else.</summary>
    public const string ChangedElsewhereTitle = "Changed elsewhere";

    /* -------------------------------------------------------------------- catalogs */

    /// <summary>The rail's label for the catalogs page.</summary>
    public const string PageCatalogs = "Catalogs";

    /// <summary>The catalogs page's heading.</summary>
    public const string CatalogsTitle = "My catalogs";

    /// <summary>The empty catalogs page's heading.</summary>
    public const string CatalogsEmptyTitle = "No catalogs yet";

    /// <summary>What a catalog is for, on the empty catalogs page.</summary>
    public const string CatalogsEmptyHint =
        "A catalog holds everything you might ever need, such as all you could pack for a holiday.";

    /// <summary>The button that creates a catalog.</summary>
    public const string NewCatalog = "New catalog";

    /// <summary>The name a new catalog starts with.</summary>
    public const string NewCatalogName = "New catalog";

    /// <summary>The accessible name of a catalog card's menu.</summary>
    public const string CatalogActions = "Catalog actions";

    /// <summary>The button, and the dialog, that rename a catalog.</summary>
    public const string RenameCatalog = "Rename the catalog";

    /// <summary>The question asked before a catalog is deleted.</summary>
    public const string ConfirmDeleteCatalogTitle = "Delete this catalog?";

    /// <summary>The button that leaves an open catalog.</summary>
    public const string BackToCatalogs = "Back to the catalogs";

    /// <summary>The heading of a catalog without categories.</summary>
    public const string EmptyCatalogTitle = "Empty catalog";

    /// <summary>The button that starts a list from a catalog, on the lists page.</summary>
    public const string NewListFromCatalog = "New list from a catalog…";

    /// <summary>The button that starts a list from the catalog it is on.</summary>
    public const string NewListHere = "New list…";

    /// <summary>The pick page's heading when it makes a list.</summary>
    public const string NewListFromCatalogTitle = "New list from a catalog";

    /// <summary>The menu entry that copies a list into a catalog.</summary>
    public const string SaveAsCatalog = "Save as catalog";

    /// <summary>The title of the message that says a list was saved as a catalog.</summary>
    public const string CatalogSavedTitle = "Catalog saved";

    /// <summary>The button that picks items for the open list.</summary>
    public const string AddFromCatalog = "Add from a catalog…";

    /// <summary>The pick page's button that adds the items.</summary>
    public const string AddPicked = "Add";

    /// <summary>What the pick page says of an item the list already holds.</summary>
    public const string AlreadyInList = "Already in the list";

    /// <summary>The title of the message that says how many items were added.</summary>
    public const string ItemsAddedTitle = "Items added";

    /// <summary>The pick page's button that makes the list.</summary>
    public const string Create = "Create";

    /// <summary>The label of the pick page's catalog selector.</summary>
    public const string CatalogLabel = "Catalog";

    /// <summary>The label of the new list's name.</summary>
    public const string ListNameLabel = "Name of the list";

    /// <summary>What to do when there is no catalog to pick from.</summary>
    public const string PickEmptyHint = "Create one under \"Catalogs\", or import a list file there.";

    /// <summary>Header of the remote database card.</summary>
    public const string RemoteHeader = "Remote database";

    /// <summary>What the remote database card is for.</summary>
    public const string RemoteDescription
        = "A connection to a PostgreSQL server such as Neon. Your lists stay in the local database for now: this saves and tests the connection.";

    /// <summary>The accessible name of the box a connection string is pasted into.</summary>
    public const string RemotePaste = "Connection string";

    /// <summary>What a pasted connection string looks like.</summary>
    public const string RemotePasteHint = "postgresql://user:password@host/database";

    /// <summary>The button that spreads the pasted string over the fields.</summary>
    public const string RemoteFill = "Fill in";

    /// <summary>The warning when a pasted string asks for less than a checked certificate.</summary>
    public const string RemoteServerNotChecked =
        "The server's identity will not be checked: see SSL Mode in the additional parameters.";

    /// <summary>The label of the host name.</summary>
    public const string RemoteHost = "Host";

    /// <summary>The label of the port.</summary>
    public const string RemotePort = "Port";

    /// <summary>The label of the database name.</summary>
    public const string RemoteDatabaseName = "Database";

    /// <summary>The label of the user name.</summary>
    public const string RemoteUsername = "User name";

    /// <summary>The label of the password.</summary>
    public const string RemotePassword = "Password";

    /// <summary>The label of the additional parameters.</summary>
    public const string RemoteParameters = "Additional parameters";

    /// <summary>An example of additional parameters.</summary>
    public const string RemoteParametersHint = "Timeout=15;Channel Binding=Require";

    /// <summary>What the empty password box says when a password is saved.</summary>
    public const string RemotePasswordKeep = "Saved. Leave empty to keep it.";

    /// <summary>The button that tries the connection out.</summary>
    public const string RemoteTest = "Test connection";

    /// <summary>The button that saves the connection.</summary>
    public const string RemoteSave = "Save";

    /// <summary>The button that forgets the connection.</summary>
    public const string RemoveRemote = "Remove";

    /// <summary>The title of a connection test's outcome.</summary>
    public const string RemoteTestTitle = "Connection test";

    /// <summary>The title of the message that says the connection was saved.</summary>
    public const string RemoteSavedTitle = "Connection saved";

    /// <summary>The title of the message that says why it was not.</summary>
    public const string RemoteFailedTitle = "Connection not saved";

    /// <summary>The status when there is no connection.</summary>
    public const string RemoteNotSetUp = "Not set up.";

    /// <summary>The status when the password survives a restart.</summary>
    public const string RemotePasswordKept = "The password is kept in this system's protected storage.";

    /// <summary>The status when it does not.</summary>
    public const string RemotePasswordNotKept
        = "The password is not kept: it is asked again after a restart.";

    /// <summary>The question asked before the connection is forgotten.</summary>
    public const string RemoteRemoveTitle = "Remove the connection?";

    /// <summary>What forgetting the connection does.</summary>
    public const string RemoteRemoveMessage
        = "The saved connection and its password are deleted from this computer. The database itself is not touched.";
}
