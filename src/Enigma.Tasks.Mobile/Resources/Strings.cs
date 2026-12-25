namespace Enigma.Tasks.Mobile.Resources;

/// <summary>
/// Every piece of wording the interface shows, in one place.
/// </summary>
/// <remarks>
/// English, as Enigma.Tasks is. Constants rather than a resource file: there is one language, and a
/// constant is what a XAML <c>{x:Static}</c> and a ViewModel can both read without a lookup that can
/// silently miss.
/// </remarks>
public static class Strings
{
    /// <summary>The application's name, as the launcher shows it.</summary>
    /// <remarks>The Android head repeats it in its manifest labels; change them together.</remarks>
    public const string AppName = "Enigma tasks";

    /// <summary>The Lists page's header.</summary>
    public const string ListsHeader = "Lists";

    /// <summary>The Lists page's empty-state title.</summary>
    public const string NoListsTitle = "No lists yet";

    /// <summary>The Lists page's empty-state explanation.</summary>
    public const string NoListsHint =
        "Create a list for the things you pack, shop or check again and again — or import one exported from Enigma.Tasks.";

    /// <summary>A dialog's cancel button.</summary>
    public const string Cancel = "Cancel";

    /// <summary>A dialog's default confirm button.</summary>
    public const string Ok = "OK";

    /// <summary>The message shown when one file of an earlier version could not be read; {0} is the file, {1} why.</summary>
    public const string OneFileUnreadable = "{0} could not be read and was left untouched: {1}";

    /// <summary>The message shown when several files of an earlier version could not be read; {0} is how many.</summary>
    public const string SomeFilesUnreadable = "{0} list files could not be read and were left untouched.";

    /// <summary>The message shown when the database could not be read; {0} is why.</summary>
    public const string LoadFailed = "Your lists could not be read: {0}";

    /// <summary>The message shown when a scheduled save failed; {0} is the list, {1} why.</summary>
    public const string SaveFailed = "\"{0}\" could not be saved: {1}";

    /// <summary>The message shown once the lists were read again after a refused save; {0} is why it was refused, as a sentence.</summary>
    public const string ChangedElsewhere = "{0} The lists were read again.";

    /// <summary>The button of the Lists and Catalogs pages that reads them again from the database.</summary>
    public const string Refresh = "Refresh";

    /// <summary>The Lists page's "new list" button.</summary>
    public const string NewList = "New list";

    /// <summary>The title of the dialog that names a new list.</summary>
    public const string NewListTitle = "New list";

    /// <summary>The placeholder of a list-name box.</summary>
    public const string ListNamePlaceholder = "List name";

    /// <summary>The confirm button that creates something.</summary>
    public const string Create = "Create";

    /// <summary>The menu entry and confirm button that renames something.</summary>
    public const string Rename = "Rename";

    /// <summary>The title of the dialog that renames a list.</summary>
    public const string RenameListTitle = "Rename the list";

    /// <summary>The menu entry that duplicates a list.</summary>
    public const string Duplicate = "Duplicate";

    /// <summary>The menu entry and confirm button that deletes something.</summary>
    public const string Delete = "Delete";

    /// <summary>The title of the dialog confirming a list deletion; {0} is the list.</summary>
    public const string DeleteListTitle = "Delete \"{0}\"?";

    /// <summary>The explanation of the dialog confirming a list deletion.</summary>
    public const string DeleteListMessage =
        "The list is removed from this phone. Export it first if you want to keep a copy.";

    /// <summary>The accessible name of a list card's menu button; {0} is the list.</summary>
    public const string ListActionsFor = "Actions for {0}";

    /// <summary>The message after a list was deleted; {0} is the list.</summary>
    public const string ListDeleted = "\"{0}\" deleted.";

    /// <summary>The message after a list was duplicated; {0} is the copy.</summary>
    public const string ListDuplicated = "\"{0}\" created.";

    /// <summary>The message when a list could not be created; {0} is why.</summary>
    public const string CreateFailed = "The list could not be created: {0}";

    /// <summary>The message when a list could not be duplicated; {0} is why.</summary>
    public const string DuplicateFailed = "The list could not be duplicated: {0}";

    /// <summary>The message when a list could not be renamed; {0} is why.</summary>
    public const string RenameFailed = "The list could not be renamed: {0}";

    /// <summary>The message when a list could not be deleted; {0} is why.</summary>
    public const string DeleteFailed = "The list could not be deleted: {0}";

    /// <summary>The Checklist page's empty-state title.</summary>
    public const string EmptyListTitle = "This list is empty";

    /// <summary>The Checklist page's empty-state explanation.</summary>
    public const string EmptyListHint = "Add a first category — \"Clothes\", \"Pharmacy\" — then the items under it.";

    /// <summary>The edit-mode toggle's accessible name.</summary>
    public const string EditList = "Edit the list";

    /// <summary>The accessible name of the Lists and Checklist pages' menu button.</summary>
    public const string MoreActions = "More actions";

    /// <summary>The menu entry that unticks every item of the list or of a category.</summary>
    public const string UntickAll = "Untick everything";

    /// <summary>The menu entry that renames the open list.</summary>
    public const string RenameListMenu = "Rename the list";

    /// <summary>The button that adds a category.</summary>
    public const string AddCategory = "Add a category";

    /// <summary>The title of the dialog that names a new category.</summary>
    public const string AddCategoryTitle = "New category";

    /// <summary>The placeholder of a category-name box.</summary>
    public const string CategoryNamePlaceholder = "Category name";

    /// <summary>The title of the dialog that renames a category.</summary>
    public const string RenameCategoryTitle = "Rename the category";

    /// <summary>The title of the dialog that renames an item.</summary>
    public const string RenameItemTitle = "Rename the item";

    /// <summary>The placeholder of an item-name box.</summary>
    public const string ItemPlaceholder = "Item name";

    /// <summary>The button that adds an item to a category.</summary>
    public const string AddItem = "Add an item";

    /// <summary>The accessible name of that button, and the title of the dialog it opens; the category's name goes in.</summary>
    public const string AddItemTo = "Add an item to {0}";

    /// <summary>The menu entry that moves something up.</summary>
    public const string MoveUp = "Move up";

    /// <summary>The menu entry that moves something down.</summary>
    public const string MoveDown = "Move down";

    /// <summary>The title of the dialog confirming a non-empty category deletion; {0} is the category.</summary>
    public const string DeleteCategoryTitle = "Delete \"{0}\"?";

    /// <summary>The explanation of that dialog; {0} is how many items it holds.</summary>
    public const string DeleteCategoryMessage = "It still holds {0} items. You can undo this right after.";

    /// <summary>The accessible name of a category's menu button; {0} is the category.</summary>
    public const string CategoryActionsFor = "Actions for {0}";

    /// <summary>The accessible name of an item's menu button; {0} is the item.</summary>
    public const string ItemActionsFor = "Actions for {0}";

    /// <summary>The accessible name of an item's trash button; {0} is the item.</summary>
    public const string DeleteItemFor = "Delete {0}";

    /// <summary>The message after something was deleted; {0} is what.</summary>
    public const string Deleted = "\"{0}\" deleted.";

    /// <summary>The message after a deletion was undone; {0} is what.</summary>
    public const string Restored = "\"{0}\" restored.";

    /// <summary>The snackbar action that puts a deletion back.</summary>
    public const string Undo = "Undo";

    /// <summary>The menu entry and button that exports a list.</summary>
    public const string Export = "Export as JSON";

    /// <summary>The title of the system picker that saves an exported list.</summary>
    public const string ExportPickerTitle = "Export the list";

    /// <summary>The menu entry that imports lists.</summary>
    public const string Import = "Import lists";

    /// <summary>The empty state's import button.</summary>
    public const string ImportFromFile = "Import from a file";

    /// <summary>The title of the system picker that opens lists to import.</summary>
    public const string ImportPickerTitle = "Import lists";

    /// <summary>The name of the JSON file type in the pickers.</summary>
    public const string JsonFileType = "JSON list";

    /// <summary>The message after an export; {0} is the list, {1} the file written.</summary>
    public const string Exported = "\"{0}\" exported as {1}.";

    /// <summary>The message when an export failed; {0} is why.</summary>
    public const string ExportFailed = "The list could not be exported: {0}";

    /// <summary>The message after one list was imported; {0} is the list.</summary>
    public const string ImportedOne = "\"{0}\" imported.";

    /// <summary>The message after several lists were imported; {0} is how many.</summary>
    public const string ImportedMany = "{0} lists imported.";

    /// <summary>The message about one file that could not be imported; {0} is the file, {1} why.</summary>
    public const string ImportRefused = "{0} could not be imported: {1}";

    /// <summary>The message about several files that could not be imported; {0} is how many.</summary>
    public const string ImportRefusedMany = "{0} files could not be imported — they are not lists this app can read.";

    /// <summary>The Settings page's header, and the menu entry that opens it.</summary>
    public const string SettingsHeader = "Settings";

    /// <summary>The theme section's title.</summary>
    public const string ThemeSection = "Theme";

    /// <summary>The theme choice that follows the phone.</summary>
    public const string ThemeSystem = "System — follow the phone's dark mode";

    /// <summary>The light theme choice.</summary>
    public const string ThemeLight = "Light";

    /// <summary>The dark theme choice.</summary>
    public const string ThemeDark = "Dark";

    /// <summary>The database section's title.</summary>
    public const string DatabaseSection = "Database";

    /// <summary>The label of the switch between the two databases, and its accessible name.</summary>
    public const string DatabaseToggle = "Use a remote database";

    /// <summary>What the switch says while the lists are on the phone.</summary>
    public const string DatabaseLocal = "On this phone";

    /// <summary>What the switch says while the lists are on a server.</summary>
    public const string DatabaseRemote = "Remote (PostgreSQL)";

    /// <summary>What to know about the lists on the phone.</summary>
    public const string DatabaseLocalHint =
        "Your lists are in this app's private storage on the phone. Uninstalling the app deletes them: export what you want to keep.";

    /// <summary>The about section's title.</summary>
    public const string AboutSection = "About";

    /// <summary>The version line; {0} is the version.</summary>
    public const string VersionLine = AppName + " {0}";

    /// <summary>What the app is compatible with.</summary>
    public const string AboutHint =
        "Lists are exported in exactly the format Enigma.Tasks and the Listes web app read and write. Colours from Enigma.Avalonia.";

    /* ------------------------------------------------------------------ catalogs */

    /// <summary>The Catalogs page's header, and the Lists page's button that opens it.</summary>
    public const string CatalogsHeader = "Catalogs";

    /// <summary>The Catalogs page's empty-state title.</summary>
    public const string NoCatalogsTitle = "No catalogs yet";

    /// <summary>The Catalogs page's empty-state explanation: what catalogs are for.</summary>
    public const string NoCatalogsHint =
        "A catalog holds everything you might ever need — all you could pack for a holiday — and you build a list from it by picking what you need this time.";

    /// <summary>The Catalogs page's "new catalog" button.</summary>
    public const string NewCatalog = "New catalog";

    /// <summary>The title of the dialog that names a new catalog.</summary>
    public const string NewCatalogTitle = "New catalog";

    /// <summary>The placeholder of a catalog-name box.</summary>
    public const string CatalogNamePlaceholder = "Catalog name";

    /// <summary>The title of the dialog that renames a catalog, and the editor's menu entry.</summary>
    public const string RenameCatalogTitle = "Rename the catalog";

    /// <summary>The Catalogs page's import button.</summary>
    public const string ImportCatalogs = "Import catalogs";

    /// <summary>A catalog card's item count when it holds one item.</summary>
    public const string OneItem = "1 item";

    /// <summary>A catalog card's item count; {0} is how many items.</summary>
    public const string ManyItems = "{0} items";

    /// <summary>The accessible name of a catalog card's menu button; {0} is the catalog.</summary>
    public const string CatalogActionsFor = "Actions for {0}";

    /// <summary>The title of the dialog that confirms a catalog's deletion; {0} is the catalog.</summary>
    public const string DeleteCatalogTitle = "Delete \"{0}\"?";

    /// <summary>The body of the dialog that confirms a catalog's deletion.</summary>
    public const string DeleteCatalogMessage =
        "The catalog is removed from this phone; lists built from it stay. Export it first if you want to keep a copy.";

    /// <summary>The catalog editor's empty-state title.</summary>
    public const string EmptyCatalogTitle = "This catalog is empty";

    /// <summary>The catalog editor's empty-state explanation.</summary>
    public const string EmptyCatalogHint = "Add a first category — \"Clothes\", \"Papers\" — then everything that could go under it.";

    /// <summary>The message shown when a catalog could not be created; {0} is why.</summary>
    public const string CatalogCreateFailed = "The catalog could not be created: {0}";

    /// <summary>The message shown when a catalog could not be duplicated; {0} is why.</summary>
    public const string CatalogDuplicateFailed = "The catalog could not be duplicated: {0}";

    /// <summary>The message shown when a catalog could not be renamed; {0} is why.</summary>
    public const string CatalogRenameFailed = "The catalog could not be renamed: {0}";

    /// <summary>The message shown when a catalog could not be deleted; {0} is why.</summary>
    public const string CatalogDeleteFailed = "The catalog could not be deleted: {0}";

    /// <summary>The message shown when a catalog could not be exported; {0} is why.</summary>
    public const string CatalogExportFailed = "The catalog could not be exported: {0}";

    /// <summary>The message shown once one file was imported as a catalog; {0} is the catalog.</summary>
    public const string CatalogImportedOne = "\"{0}\" imported as a catalog.";

    /// <summary>The message shown once several files were imported as catalogs; {0} is how many.</summary>
    public const string CatalogImportedMany = "{0} catalogs imported.";

    /* ------------------------------------------------------- lists from catalogs */

    /// <summary>The Lists page's "+" menu entry that creates an empty list.</summary>
    public const string EmptyList = "Empty list";

    /// <summary>The Lists page's "+" menu entry that builds a list from a catalog.</summary>
    public const string FromCatalog = "From a catalog…";

    /// <summary>The Lists page's empty-state button that builds a list from a catalog.</summary>
    public const string NewListFromCatalog = "New list from a catalog";

    /// <summary>The header of the page that chooses the catalog to pick from.</summary>
    public const string ChooseCatalogHeader = "Choose a catalog";

    /// <summary>The catalog chooser's empty-state explanation.</summary>
    public const string ChooseCatalogEmptyHint =
        "Make a catalog first — everything you might ever need — then build your lists from it.";

    /// <summary>The catalog chooser's empty-state button, which opens the Catalogs page.</summary>
    public const string OpenCatalogs = "Open Catalogs";

    /// <summary>The line under the picker's title; {0} is the catalog picked from.</summary>
    public const string FromCatalogCaption = "from {0}";

    /// <summary>The accessible name of a picker card's select-all checkbox; {0} is the category.</summary>
    public const string SelectAllIn = "Select every item in {0}";

    /* ------------------------------------------------- catalogs and existing lists */

    /// <summary>A list card's menu entry that copies the list into a new catalog.</summary>
    public const string SaveAsCatalog = "Save as catalog";

    /// <summary>The message shown once a list was saved as a catalog; {0} is the catalog.</summary>
    public const string CatalogCreated = "Catalog \"{0}\" created.";

    /// <summary>The Checklist page's menu entry that adds items picked in a catalog.</summary>
    public const string AddFromCatalog = "Add from a catalog…";

    /// <summary>The picker's title when adding to a list; {0} is the list.</summary>
    public const string AddToListTitle = "Add to {0}";

    /// <summary>The picker's confirm button when adding to a list.</summary>
    public const string Add = "Add";

    /// <summary>The caption of a picker row whose item the list already holds.</summary>
    public const string InTheList = "in the list";

    /// <summary>The message shown once one item was added from a catalog.</summary>
    public const string OneItemAdded = "1 item added.";

    /// <summary>The message shown once items were added from a catalog; {0} is how many.</summary>
    public const string ItemsAdded = "{0} items added.";

    /* ------------------------------------------------- the remote database */

    /// <summary>The Remote database page's header.</summary>
    public const string RemoteHeader = "Remote database";

    /// <summary>The Settings page's button that opens the Remote database page.</summary>
    public const string RemoteOpen = "Set up";

    /// <summary>What the remote database is for.</summary>
    public const string RemoteHint =
        "Your lists are in a PostgreSQL database you set up, shared between your devices and with the people who use the same one.";

    /// <summary>A saved connection; {0} is the user, {1} the server, {2} the database.</summary>
    public const string RemoteSummary = "{0}@{1}/{2}";

    /// <summary>The label of the name the person goes by.</summary>
    public const string RemoteName = "Your name";

    /// <summary>What the name is for.</summary>
    public const string RemoteNameHint =
        "Everyone who uses this database chooses a different name. Use the same one on your phone and your computer to find the same lists.";

    /// <summary>The label of the connection string.</summary>
    public const string RemoteConnection = "Connection string";

    /// <summary>What a connection string looks like.</summary>
    public const string RemoteConnectionExample =
        "Host=db.example.com;Database=tasks;Username=me;Password=%password%";

    /// <summary>What happens to the password.</summary>
    public const string RemoteConnectionHint =
        "Leave %password% where the password goes: the password itself is typed below and kept by the phone's secure storage, never in this text. A postgresql:// address pasted here is rewritten this way.";

    /// <summary>The label of the password.</summary>
    public const string RemotePassword = "Password";

    /// <summary>What the empty password box says when a password is saved.</summary>
    public const string RemotePasswordKeep = "Saved. Leave empty to keep it.";

    /// <summary>The button that tries the connection out.</summary>
    public const string RemoteTest = "Test connection";

    /// <summary>The button that saves the connection.</summary>
    public const string RemoteSave = "Save";

    /// <summary>The button that forgets the connection.</summary>
    public const string RemoveRemote = "Remove";

    /// <summary>The message shown once the connection was saved.</summary>
    public const string RemoteSaved = "Connection saved.";

    /// <summary>The message shown when it was not, and nothing says why.</summary>
    public const string RemoteFailed = "The connection was not saved.";

    /// <summary>What a pasted string held that has no equivalent; {0} is the names.</summary>
    public const string RemoteIgnored = "Not carried over: {0}.";

    /// <summary>The warning when a pasted string asks for less than a checked certificate.</summary>
    public const string RemoteServerNotChecked =
        "The server's identity will not be checked: see SSL Mode in the connection string.";

    /// <summary>The message when a connection stays because its password could not be deleted; {0} says why.</summary>
    public const string RemoteNotRemoved = "Nothing was removed: the password is still stored. {0}";

    /// <summary>The status when there is no connection.</summary>
    public const string RemoteNotSetUp = "Not set up yet.";

    /// <summary>The status when the password survives a restart.</summary>
    public const string RemotePasswordKept = "The password is kept by the phone's secure storage.";

    /// <summary>The status when it does not.</summary>
    public const string RemotePasswordNotKept =
        "The password is not kept: it is asked again after a restart.";

    /// <summary>The question asked before the connection is forgotten.</summary>
    public const string RemoteRemoveTitle = "Remove the connection?";

    /// <summary>What forgetting the connection does.</summary>
    public const string RemoteRemoveMessage =
        "The saved connection and its password are deleted from this phone. The database itself is not touched.";

    /* ------------------------------------------------------- backup */

    /// <summary>What a backup is, and what importing one does.</summary>
    public const string BackupHint =
        "One JSON file holds every list and catalog of the database in use. Importing adds them to the database in use and replaces nothing — it is also how lists move between this phone and the remote database.";

    /// <summary>The button that writes everything to a file.</summary>
    public const string BackupExport = "Export everything";

    /// <summary>The button that adds a backup.</summary>
    public const string BackupImport = "Import a backup";

    /// <summary>The message after an export; {0} is how many lists, {1} how many catalogs.</summary>
    public const string BackupExported = "{0} lists and {1} catalogs exported.";

    /// <summary>The message when an export failed; {0} is why.</summary>
    public const string BackupExportFailed = "The backup could not be written: {0}";

    /// <summary>The message after an import; {0} is how many lists, {1} how many catalogs.</summary>
    public const string BackupImported = "{0} lists and {1} catalogs added.";

    /// <summary>The message about a file that could not be imported; {0} is the file, {1} why.</summary>
    public const string BackupRefused = "{0} could not be imported: {1}";

    /* ------------------------------------------------------- sharing */

    // Lists and catalogs are shared alike, and every sentence here suits both.

    /// <summary>The menu entry of a list's or a catalog's card that shares it.</summary>
    public const string ShareMenu = "Share…";

    /// <summary>The button that shares it.</summary>
    public const string Share = "Share";

    /// <summary>The hint in the box that asks who to share with.</summary>
    public const string SharePlaceholder = "Their name";

    /// <summary>The menu entry, and the button, that take a list back from everybody.</summary>
    public const string StopSharing = "Stop sharing";

    /// <summary>The menu entry, and the button, that leave somebody else's list or catalog.</summary>
    public const string Leave = "Leave";

    /// <summary>The title of the dialog that asks who to share with; {0} is the list.</summary>
    public const string ShareWith = "Share \"{0}\" with";

    /// <summary>The message once a list is shared; {0} is the list, {1} everybody it is shared with.</summary>
    public const string SharedWith = "\"{0}\" is now shared with {1}.";

    /// <summary>The message when it already was; {0} is the list, {1} the name as typed.</summary>
    public const string AlreadyShared = "\"{0}\" is already shared with {1}.";

    /// <summary>The message when nobody has that name; {0} is the name as typed.</summary>
    public const string ShareUnknown =
        "Nobody called \"{0}\" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.";

    /// <summary>The message when the name typed is one's own.</summary>
    public const string ShareSelf = "That is you: type the other person's name.";

    /// <summary>The message when the list or the catalog is somebody else's.</summary>
    public const string ShareNotOwner = "Only the person who shared it can share it further.";

    /// <summary>The caption of one's own list that others have too; {0} is who.</summary>
    public const string SharedWithCaption = "Shared with {0}";

    /// <summary>The caption of somebody else's list; {0} is who shared it.</summary>
    public const string SharedByCaption = "Shared by {0}";

    /// <summary>The title of the dialog that confirms taking a list back; {0} is the list.</summary>
    public const string StopSharingTitle = "Stop sharing \"{0}\"?";

    /// <summary>The explanation of that dialog; {0} is everybody it is shared with.</summary>
    public const string StopSharingMessage = "{0} will no longer see it. It stays with you.";

    /// <summary>The message when a list could not be taken back, being somebody else's or gone; {0} is the list.</summary>
    public const string NotYours = "\"{0}\" is not yours any more.";

    /// <summary>The title of the dialog that confirms leaving a list; {0} is the list.</summary>
    public const string LeaveTitle = "Leave \"{0}\"?";

    /// <summary>The explanation of that dialog; {0} is who the list belongs to.</summary>
    public const string LeaveMessage = "You will no longer see it. It stays with {0}, who shared it.";

    /// <summary>The message once a list was left; {0} is the list.</summary>
    public const string ListLeft = "You left \"{0}\".";

    /// <summary>The message when a list could not be left; {0} is the list, {1} why.</summary>
    public const string LeaveFailed = "\"{0}\" could not be left: {1}";
}
