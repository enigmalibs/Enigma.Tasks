using static Enigma.Tasks.Core.Localization.Localizer;

namespace Enigma.Tasks.Desktop.Resources;

/// <summary>
/// Every word the application shows, in one place.
/// </summary>
/// <remarks>
/// Both languages side by side: a missing translation does not compile, and a XAML <c>{x:Static}</c> and a
/// ViewModel read the same member. Only what is the same in both is a constant. A view reads a text when it
/// is built, so changing the language builds the page again.
/// </remarks>
public static class Strings
{
    /// <summary>The application's name.</summary>
    public static string AppName => Text("Lists", "Listes");

    /* ------------------------------------------------------------------ navigation */

    /// <summary>The rail entry for the open list.</summary>
    public static string PageChecklist => Text("Checklist", "Liste");

    /// <summary>The rail entry for the library.</summary>
    public static string PageLists => Text("Lists", "Listes");

    /// <summary>The rail entry for the preferences.</summary>
    public static string PageSettings => Text("Settings", "Paramètres");

    /* ----------------------------------------------------------------------- lists */

    /// <summary>Title of the library page.</summary>
    public static string ListsTitle => Text("My lists", "Mes listes");

    /// <summary>What the library page says when there is no list.</summary>
    public static string ListsEmptyTitle => Text("No lists yet", "Aucune liste");

    /// <summary>What to do about it.</summary>
    public static string ListsEmptyHint => Text(
        "Create a list, or open a file saved from the web app.",
        "Créez une liste, ou ouvrez un fichier enregistré depuis l’application web.");

    /// <summary>The name a new list gets.</summary>
    public static string NewListName => Text("New list", "Nouvelle liste");

    /* ------------------------------------------------------------------- checklist */

    /// <summary>What the checklist page says when no list is open.</summary>
    public static string NoListTitle => Text("No list open", "Aucune liste ouverte");

    /// <summary>What to do about it.</summary>
    public static string NoListHint => Text(
        "Pick a list under \"Lists\", or create one.",
        "Choisissez une liste dans « Listes », ou créez-en une.");

    /// <summary>Label of the command that ticks everything.</summary>
    public static string CheckAll => Text("Tick everything", "Tout cocher");

    /// <summary>Label of the command that unticks everything — the one that reuses a list.</summary>
    public static string UncheckAll => Text("Untick everything", "Tout décocher");

    /// <summary>Label of the control that folds a category.</summary>
    public static string Collapse => Text("Collapse", "Replier");

    /// <summary>Label of the control that unfolds a category.</summary>
    public static string Expand => Text("Expand", "Déplier");

    /// <summary>Label of the menu holding a category's actions.</summary>
    public static string CategoryActions => Text("Category actions", "Actions de la catégorie");

    /// <summary>What an empty category says.</summary>
    public static string EmptyCategory => Text("This category is empty.", "Cette catégorie est vide.");

    /// <summary>Title of the empty-list state.</summary>
    public static string EmptyListTitle => Text("Empty list", "Liste vide");

    /// <summary>What to do about an empty list.</summary>
    public static string EmptyListHint => Text(
        "Add a first category to get started.",
        "Ajoutez une première catégorie pour commencer.");

    /* ------------------------------------------------------------------ edit mode */

    /// <summary>Label of the control that turns editing on.</summary>
    public static string EditOn => Text("Edit the list", "Modifier la liste");

    /// <summary>Label of the control that turns editing off.</summary>
    public static string EditOff => Text("Finish editing", "Terminer les modifications");

    /// <summary>Label of the command that undoes the last deletion.</summary>
    public static string Undo => Text("Undo the deletion", "Annuler la suppression");

    /// <summary>Label of the command that adds a category.</summary>
    public static string AddCategory => Text("Add a category", "Ajouter une catégorie");

    /// <summary>Label of the command that adds an item.</summary>
    public static string AddItem => Text("Add an item", "Ajouter un élément");

    /// <summary>Placeholder of the quick-add box.</summary>
    public static string AddItemPlaceholder => Text("Add an item…", "Ajouter un élément…");

    /// <summary>Label of the command that renames the list.</summary>
    public static string RenameList => Text("Rename the list", "Renommer la liste");

    /// <summary>Label of the command that renames a category.</summary>
    public static string RenameCategory => Text("Rename the category", "Renommer la catégorie");

    /// <summary>Label of the command that renames an item.</summary>
    public static string RenameItem => Text("Rename the item", "Renommer l’élément");

    /// <summary>Label of the command that deletes a category.</summary>
    public static string DeleteCategory => Text("Delete the category", "Supprimer la catégorie");

    /// <summary>Label of the command that deletes an item.</summary>
    public static string DeleteItem => Text("Delete the item", "Supprimer l’élément");

    /// <summary>Tooltip of an item's drag handle.</summary>
    public static string DragItem => Text(
        "Move the item (drag), or use the arrows",
        "Déplacer l’élément (glisser), ou utiliser les flèches");

    /// <summary>Tooltip of a category's drag handle.</summary>
    public static string DragCategory => Text(
        "Move the category (drag), or use the arrows",
        "Déplacer la catégorie (glisser), ou utiliser les flèches");

    /// <summary>Label of the command that moves something up.</summary>
    public static string MoveUp => Text("Move up", "Monter");

    /// <summary>Label of the command that moves something down.</summary>
    public static string MoveDown => Text("Move down", "Descendre");

    /// <summary>Title of the category delete confirmation.</summary>
    public static string ConfirmDeleteCategoryTitle => Text("Delete this category?", "Supprimer cette catégorie ?");

    /// <summary>Title of the notification announcing a deletion.</summary>
    public static string DeletedTitle => Text("Deleted", "Supprimé");

    /// <summary>The name a new category gets.</summary>
    public static string NewCategoryName => Text("New category", "Nouvelle catégorie");

    /* -------------------------------------------------------------------- settings */

    /// <summary>Title of the preferences page.</summary>
    public static string SettingsTitle => Text("Settings", "Paramètres");


    /* --------------------------------------------------------------- file actions */

    /// <summary>Label of the command that creates a list.</summary>
    public static string NewList => Text("New list", "Nouvelle liste");

    /// <summary>Label of the command that reads a list from a file.</summary>
    /// <remarks>
    /// "Import", not "open": the command does not show a file, it copies one into the
    /// lists. The glyph beside it says the same thing.
    /// </remarks>
    public static string ImportFile => Text("Import a file…", "Importer un fichier…");

    /// <summary>Label of the command that reads the lists again from the database.</summary>
    public static string Refresh => Text("Refresh", "Actualiser");

    /// <summary>Title of the import dialog.</summary>
    public static string ImportFileTitle => Text("Import a file", "Importer un fichier");

    /// <summary>Label of the command that reads a pasted list.</summary>
    public static string PasteList => Text("Paste a list…", "Coller une liste…");

    /// <summary>Label of the command that opens a list.</summary>
    public static string Open => Text("Open", "Ouvrir");

    /// <summary>Label of the command that copies a list.</summary>
    public static string Duplicate => Text("Duplicate", "Dupliquer");

    /// <summary>Label of the command that renames a list.</summary>
    public static string Rename => Text("Rename…", "Renommer…");

    /// <summary>Label of the command that writes a list as JSON.</summary>
    public static string ExportJson => Text("Export as JSON…", "Exporter en JSON…");

    /// <summary>Label of the command that writes a list as Markdown.</summary>
    public static string ExportMarkdown => Text("Export as Markdown…", "Exporter en Markdown…");

    /// <summary>Title of the JSON export dialog.</summary>
    public static string ExportJsonTitle => Text("Export as JSON", "Exporter en JSON");

    /// <summary>Title of the Markdown export dialog.</summary>
    public static string ExportMarkdownTitle => Text("Export as Markdown", "Exporter en Markdown");

    /// <summary>Label of the command that deletes a list.</summary>
    public static string Delete => Text("Delete…", "Supprimer…");

    /// <summary>Label of the menu holding a list's actions.</summary>
    public static string ListActions => Text("List actions", "Actions de la liste");

    /* --------------------------------------------------------------- file filters */

    /// <summary>The picker entry covering both formats.</summary>
    public static string FileTypeLists => Text("Lists (JSON or Markdown)", "Listes (JSON ou Markdown)");

    /// <summary>The picker entry for the application's own format.</summary>
    public static string FileTypeJson => Text("JSON list", "Liste JSON");

    /// <summary>The picker entry for Markdown.</summary>
    public static string FileTypeMarkdown => Text("Markdown list", "Liste Markdown");

    /* -------------------------------------------------------------------- dialogs */

    /// <summary>Title of the rename dialog.</summary>
    public static string RenameListTitle => Text("Rename the list", "Renommer la liste");

    /// <summary>Title of the paste dialog.</summary>
    public static string PasteTitle => Text("Paste a list", "Coller une liste");

    /// <summary>What the paste dialog explains.</summary>
    public static string PasteHint => Text(
        "Paste a list written in Markdown — \"# Title\", \"## Category\", \"- [ ] item\" — or the contents of one of the application's JSON files.",
        "Collez une liste écrite en Markdown — « # Titre », « ## Catégorie », « - [ ] élément » — ou le contenu d’un fichier JSON de l’application.");

    /// <summary>Placeholder of the paste box.</summary>
    public static string PastePlaceholder => Text(
        "# My list\n\n## A category\n\n- [ ] An item",
        "# Ma liste\n\n## Une catégorie\n\n- [ ] Un élément");

    /// <summary>Title of the delete confirmation.</summary>
    public static string ConfirmDeleteListTitle => Text("Delete this list?", "Supprimer cette liste ?");

    /// <summary>Label of the button that confirms a deletion.</summary>
    public static string ConfirmDelete => Text("Delete", "Supprimer");

    /// <summary>Label of the button that cancels.</summary>
    public static string Cancel => Text("Cancel", "Annuler");

    /// <summary>Label of the button that confirms.</summary>
    public const string Ok = "OK";

    /// <summary>Label of the button that imports.</summary>
    public static string Import => Text("Import", "Importer");

    /* ---------------------------------------------------------------- notifications */

    /// <summary>Title of a notification announcing something went well.</summary>
    public static string DoneTitle => Text("Done", "C’est fait");

    /// <summary>Title of a notification announcing a file could not be read.</summary>
    public static string ImportFailedTitle => Text("Import failed", "Importation impossible");

    /// <summary>Title of a notification announcing a file could not be written.</summary>
    public static string ExportFailedTitle => Text("Export failed", "Exportation impossible");

    /// <summary>Title of a notification announcing a list could not be deleted.</summary>
    public static string DeleteFailedTitle => Text("Delete failed", "Suppression impossible");

    /// <summary>Header of the theme card.</summary>
    public static string ThemeHeader => Text("Theme", "Thème");

    /// <summary>Description of the theme card.</summary>
    public static string ThemeDescription => Text(
        "Light, dark, or the system's.",
        "Clair, sombre, ou celui du système.");

    /// <summary>Label of the theme that follows the operating system.</summary>
    public static string ThemeSystem => Text("System", "Système");

    /// <summary>Label of the dark theme.</summary>
    public static string ThemeDark => Text("Dark", "Sombre");

    /// <summary>Label of the light theme.</summary>
    public static string ThemeLight => Text("Light", "Clair");

    /// <summary>Header of the language card.</summary>
    public static string LanguageHeader => Text("Language", "Langue");

    /// <summary>Description of the language card.</summary>
    public static string LanguageDescription => Text("The language of this application.", "La langue de cette application.");

    /// <summary>The English language, in English whatever the current one: whoever needs it can read it.</summary>
    public const string English = "English";

    /// <summary>The French language, in French whatever the current one.</summary>
    public const string French = "Français";

    /// <summary>Header of the database card.</summary>
    public static string DatabaseHeader => Text("Database", "Base de données");

    /// <summary>Description of the database card.</summary>
    public static string DatabaseDescription => Text(
        "Where your lists are kept: in a file on this computer, or in a PostgreSQL database that several devices and people can reach.",
        "Où sont vos listes : dans un fichier sur cet ordinateur, ou dans une base de données PostgreSQL accessible à plusieurs appareils et à plusieurs personnes.");

    /// <summary>The accessible name of the switch between the two databases.</summary>
    public static string DatabaseToggle => Text("Use a remote database", "Utiliser une base de données distante");

    /// <summary>What the switch says while the lists are in the local file.</summary>
    public static string DatabaseLocal => Text("On this computer", "Sur cet ordinateur");

    /// <summary>What the switch says while the lists are on a server.</summary>
    public static string DatabaseRemote => Text("Remote (PostgreSQL)", "Distante (PostgreSQL)");

    /// <summary>What to know about the local file.</summary>
    public static string DatabaseLocalHint => Text(
        "This file is created by itself when it is not there.",
        "Ce fichier est créé tout seul quand il n’existe pas.");

    /// <summary>Header of the preferences-file card.</summary>
    public static string SettingsFileHeader => Text("Preferences file", "Fichier de préférences");

    /// <summary>Header of the about card.</summary>
    public static string AboutHeader => Text("About", "À propos");

    /// <summary>Header of the format card.</summary>
    public static string FormatHeader => Text("File format", "Format des fichiers");

    /// <summary>Description of the format card.</summary>
    public static string FormatDescription => Text(
        "Lists are exported in the Listes web app's own JSON format (schemaVersion 1), byte for byte: a file written here opens there, and the other way round. Import and export also accept Markdown — \"# Title / ## Category / - [ ] item\".",
        "Les listes sont exportées au format JSON de l’application web Listes (schemaVersion 1), à l’octet près : un fichier écrit ici s’ouvre là-bas, et inversement. L’import et l’export acceptent aussi le Markdown « # Titre / ## Catégorie / - [ ] élément ».");

    /* ---------------------------------------------------------------------- errors */

    /// <summary>Title of the notification shown when an earlier version's files could not be imported.</summary>
    public static string WorkspaceProblemTitle => Text("Unreadable files", "Fichiers illisibles");

    /// <summary>Title of the notification shown when the lists could not be read at all.</summary>
    public static string LoadFailedTitle => Text("Your lists could not be read", "Vos listes n’ont pas pu être lues");

    /// <summary>Title of the notification shown when the remote database still gives no answer.</summary>
    public static string StillOfflineTitle => Text("Still offline", "Toujours hors ligne");

    /// <summary>Label of the button that asks the remote database again.</summary>
    public static string TryAgain => Text("Try again", "Réessayer");

    /// <summary>Title of the notification shown when a list could not be written.</summary>
    public static string SaveFailedTitle => Text("Save failed", "Enregistrement impossible");

    /// <summary>Title of the notification shown when something failed that nobody was waiting for.</summary>
    public static string FailureTitle => Text("Something went wrong", "Un problème est survenu");

    /// <summary>Title of the notification shown when a list was changed by somebody else.</summary>
    public static string ChangedElsewhereTitle => Text("Changed elsewhere", "Modifié ailleurs");

    /* -------------------------------------------------------------------- catalogs */

    /// <summary>The rail's label for the catalogs page.</summary>
    public static string PageCatalogs => Text("Catalogs", "Catalogues");

    /// <summary>The catalogs page's heading.</summary>
    public static string CatalogsTitle => Text("My catalogs", "Mes catalogues");

    /// <summary>The empty catalogs page's heading.</summary>
    public static string CatalogsEmptyTitle => Text("No catalogs yet", "Aucun catalogue");

    /// <summary>What a catalog is for, on the empty catalogs page.</summary>
    public static string CatalogsEmptyHint => Text(
        "A catalog holds everything you might ever need, such as all you could pack for a holiday.",
        "Un catalogue contient tout ce dont vous pourriez avoir besoin, par exemple tout ce qu’on peut emporter en vacances.");

    /// <summary>The button that creates a catalog.</summary>
    public static string NewCatalog => Text("New catalog", "Nouveau catalogue");

    /// <summary>The name a new catalog starts with.</summary>
    public static string NewCatalogName => Text("New catalog", "Nouveau catalogue");

    /// <summary>The accessible name of a catalog card's menu.</summary>
    public static string CatalogActions => Text("Catalog actions", "Actions du catalogue");

    /// <summary>The button, and the dialog, that rename a catalog.</summary>
    public static string RenameCatalog => Text("Rename the catalog", "Renommer le catalogue");

    /// <summary>The question asked before a catalog is deleted.</summary>
    public static string ConfirmDeleteCatalogTitle => Text("Delete this catalog?", "Supprimer ce catalogue ?");

    /// <summary>The button that leaves an open catalog.</summary>
    public static string BackToCatalogs => Text("Back to the catalogs", "Retour aux catalogues");

    /// <summary>The heading of a catalog without categories.</summary>
    public static string EmptyCatalogTitle => Text("Empty catalog", "Catalogue vide");

    /// <summary>The button that starts a list from a catalog, on the lists page.</summary>
    public static string NewListFromCatalog => Text("New list from a catalog…", "Nouvelle liste depuis un catalogue…");

    /// <summary>The button that starts a list from the catalog it is on.</summary>
    public static string NewListHere => Text("New list…", "Nouvelle liste…");

    /// <summary>The pick page's heading when it makes a list.</summary>
    public static string NewListFromCatalogTitle => Text("New list from a catalog", "Nouvelle liste");

    /// <summary>The menu entry that copies a list into a catalog.</summary>
    public static string SaveAsCatalog => Text("Save as catalog", "Enregistrer comme catalogue");

    /// <summary>The title of the message that says a list was saved as a catalog.</summary>
    public static string CatalogSavedTitle => Text("Catalog saved", "Catalogue enregistré");

    /// <summary>The button that picks items for the open list.</summary>
    public static string AddFromCatalog => Text("Add from a catalog…", "Ajouter depuis un catalogue…");

    /// <summary>The pick page's button that adds the items.</summary>
    public static string AddPicked => Text("Add", "Ajouter");

    /// <summary>What the pick page says of an item the list already holds.</summary>
    public static string AlreadyInList => Text("Already in the list", "Déjà dans la liste");

    /// <summary>The title of the message that says how many items were added.</summary>
    public static string ItemsAddedTitle => Text("Items added", "Éléments ajoutés");

    /// <summary>The pick page's button that makes the list.</summary>
    public static string Create => Text("Create", "Créer");

    /// <summary>The label of the pick page's catalog selector.</summary>
    public static string CatalogLabel => Text("Catalog", "Catalogue");

    /// <summary>The label of the new list's name.</summary>
    public static string ListNameLabel => Text("Name of the list", "Nom de la liste");

    /// <summary>What to do when there is no catalog to pick from.</summary>
    public static string PickEmptyHint => Text(
        "Create one under \"Catalogs\", or import a list file there.",
        "Créez-en un dans « Catalogues », ou importez-y un fichier de liste.");

    /// <summary>The warning when a pasted string asks for less than a checked certificate.</summary>
    public static string RemoteServerNotChecked => Text(
        "The server's identity will not be checked: see SSL Mode in the connection string.",
        "L’identité du serveur ne sera pas vérifiée : voyez SSL Mode dans la chaîne de connexion.");

    /// <summary>The label of the name the person goes by.</summary>
    public static string RemoteName => Text("Your name", "Votre nom");

    /// <summary>What the name is for.</summary>
    public static string RemoteNameHint => Text(
        "Everyone who uses this database chooses a different name. Use the same one on your phone and your computer to find the same lists.",
        "Chaque personne qui utilise cette base de données choisit un nom différent. Prenez le même sur votre téléphone et votre ordinateur pour retrouver les mêmes listes.");

    /// <summary>The label of the connection string.</summary>
    public static string RemoteConnection => Text("Connection string", "Chaîne de connexion");

    /// <summary>What a connection string looks like.</summary>
    public const string RemoteConnectionExample =
        "Host=db.example.com;Database=tasks;Username=me;Password=%password%";

    /// <summary>What happens to the password.</summary>
    public static string RemoteConnectionHint => Text(
        "Leave %password% where the password goes: the password itself is typed below and kept by the system, never in this text. A postgresql:// address pasted here is rewritten this way.",
        "Laissez %password% à la place du mot de passe : il se saisit plus bas et il est conservé par le système, jamais dans ce texte. Une adresse postgresql:// collée ici est réécrite de cette façon.");

    /// <summary>The label of the password.</summary>
    public static string RemotePassword => Text("Password", "Mot de passe");

    /// <summary>What the empty password box says when a password is saved.</summary>
    public static string RemotePasswordKeep => Text(
        "Saved. Leave empty to keep it.",
        "Enregistré. Laissez vide pour le garder.");

    /// <summary>The button that tries the connection out.</summary>
    public static string RemoteTest => Text("Test connection", "Tester la connexion");

    /// <summary>The button that saves the connection.</summary>
    public static string RemoteSave => Text("Save", "Enregistrer");

    /// <summary>The button that forgets the connection.</summary>
    public static string RemoveRemote => Text("Remove", "Retirer");

    /// <summary>The title of a connection test's outcome.</summary>
    public static string RemoteTestTitle => Text("Connection test", "Test de la connexion");

    /// <summary>The title of the message that says the connection was saved.</summary>
    public static string RemoteSavedTitle => Text("Connection saved", "Connexion enregistrée");

    /// <summary>The title of the message that says why it was not.</summary>
    public static string RemoteFailedTitle => Text("Connection not saved", "Connexion non enregistrée");

    /// <summary>The status when there is no connection.</summary>
    public static string RemoteNotSetUp => Text(
        "Not set up yet: enter your name, the connection string and the password, then save.",
        "Pas encore configurée : saisissez votre nom, la chaîne de connexion et le mot de passe, puis enregistrez.");

    /// <summary>The status when the password survives a restart.</summary>
    public static string RemotePasswordKept => Text(
        "The password is kept in this system's protected storage.",
        "Le mot de passe est conservé dans le stockage protégé de ce système.");

    /// <summary>The status when it does not.</summary>
    public static string RemotePasswordNotKept => Text(
        "The password is not kept: it is asked again after a restart.",
        "Le mot de passe n’est pas conservé : il est redemandé après un redémarrage.");

    /// <summary>The question asked before the connection is forgotten.</summary>
    public static string RemoteRemoveTitle => Text("Remove the connection?", "Retirer la connexion ?");

    /// <summary>What forgetting the connection does.</summary>
    public static string RemoteRemoveMessage => Text(
        "The saved connection and its password are deleted from this computer. The database itself is not touched.",
        "La connexion enregistrée et son mot de passe sont supprimés de cet ordinateur. La base de données elle-même n’est pas modifiée.");

    /// <summary>The title of what a backup reports.</summary>
    public static string BackupTitle => Text("Backup", "Sauvegarde");

    /// <summary>The button that writes everything to a file.</summary>
    public static string BackupExport => Text("Export everything…", "Tout exporter…");

    /// <summary>The button that adds a backup.</summary>
    public static string BackupImport => Text("Import a backup…", "Importer une sauvegarde…");

    /// <summary>Title of the dialog that asks where to write a backup.</summary>
    public static string BackupExportTitle => Text(
        "Export every list and catalog",
        "Exporter toutes les listes et tous les catalogues");

    /// <summary>Title of the dialog that asks for a backup.</summary>
    public static string BackupImportTitle => Text("Import a backup", "Importer une sauvegarde");

    /// <summary>What a backup is, and what importing one does.</summary>
    public static string BackupHint => Text(
        "One JSON file holds every list and catalog of the database in use. Importing adds them to the database in use and replaces nothing — it is also how lists move between this computer and the remote database.",
        "Un seul fichier JSON contient toutes les listes et tous les catalogues de la base de données utilisée. L’importer les ajoute à la base utilisée et ne remplace rien — c’est aussi ainsi que les listes passent de cet ordinateur à la base distante, et inversement.");

    /// <summary>The title of what sharing a list or a catalog reports.</summary>
    public static string ShareTitle => Text("Sharing", "Partage");

    /// <summary>The menu entry that shares a list or a catalog.</summary>
    public static string ShareMenu => Text("Share…", "Partager…");

    /// <summary>The button that shares it.</summary>
    public static string Share => Text("Share", "Partager");

    /// <summary>The menu entry, and the button, that take a list or a catalog back from everybody.</summary>
    public static string StopSharing => Text("Stop sharing", "Ne plus partager");

    /// <summary>The menu entry, and the button, that leave somebody else's list or catalog.</summary>
    public static string Leave => Text("Leave", "Quitter");

    /// <summary>The answer when the name typed is one's own.</summary>
    public static string ShareSelf => Text(
        "That is you: type the other person's name.",
        "C’est vous : saisissez le nom de l’autre personne.");

    /// <summary>The answer when the list or the catalog is somebody else's.</summary>
    public static string ShareNotOwner => Text(
        "Only the person who shared it can share it further.",
        "Seule la personne qui l’a partagé peut le partager davantage.");

    /// <summary>The caption of somebody else's list or catalog; {0} is who shared it.</summary>
    public static string SharedByFormat => Text("Shared by {0}", "Partagé par {0}");

    /// <summary>The version line of the about card; {0} is the version.</summary>
    public const string VersionFormat = "Version {0}";

    /* --------------------------------------------------------------------- the keyring */

    // Why a password could not be kept on Linux, for the sentence that says that it was not.

    /// <summary>The program that reaches the keyring is missing.</summary>
    public static string KeyringNotInstalled => Text(
        "secret-tool is not installed (package libsecret, or libsecret-tools on Debian and Ubuntu).",
        "secret-tool n’est pas installé (paquet libsecret, ou libsecret-tools sur Debian et Ubuntu).");

    /// <summary>The keyring said nothing in time.</summary>
    public static string KeyringNoAnswer => Text("The keyring did not answer.", "Le trousseau n’a pas répondu.");
}
