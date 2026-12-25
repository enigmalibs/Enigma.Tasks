using static Enigma.Tasks.Core.Localization.Localizer;

namespace Enigma.Tasks.Mobile.Resources;

/// <summary>
/// Every piece of wording the interface shows, in one place.
/// </summary>
/// <remarks>
/// Both languages side by side rather than in resource files: a missing translation does not compile, and
/// a XAML <c>{x:Static}</c> and a ViewModel read the same member. Only what is the same in both is a
/// constant. A view reads a text when it is built, so changing the language builds the pages again.
/// </remarks>
public static class Strings
{
    /// <summary>The application's name, as the launcher shows it.</summary>
    /// <remarks>The Android head repeats it in its manifest labels; change them together.</remarks>
    public const string AppName = "Enigma tasks";

    /// <summary>The Lists page's header.</summary>
    public static string ListsHeader => Text("Lists", "Listes");

    /// <summary>The Lists page's empty-state title.</summary>
    public static string NoListsTitle => Text("No lists yet", "Aucune liste");

    /// <summary>The Lists page's empty-state explanation.</summary>
    public static string NoListsHint => Text(
        "Create a list for the things you pack, shop or check again and again — or import one exported from Enigma.Tasks.",
        "Créez une liste pour ce que vous emportez, achetez ou vérifiez régulièrement — ou importez-en une exportée depuis Enigma.Tasks.");

    /// <summary>A dialog's cancel button.</summary>
    public static string Cancel => Text("Cancel", "Annuler");

    /// <summary>A dialog's default confirm button.</summary>
    public const string Ok = "OK";

    /// <summary>The message shown when one file of an earlier version could not be read; {0} is the file, {1} why.</summary>
    public static string OneFileUnreadable => Text(
        "{0} could not be read and was left untouched: {1}",
        "{0} n’a pas pu être lu et a été laissé tel quel : {1}");

    /// <summary>The message shown when several files of an earlier version could not be read.</summary>
    /// <param name="files">How many.</param>
    public static string SomeFilesUnreadable(int files) => Count(
        files,
        $"{files} list file could not be read and was left untouched.",
        $"{files} list files could not be read and were left untouched.",
        $"{files} fichier de liste n’a pas pu être lu et a été laissé tel quel.",
        $"{files} fichiers de listes n’ont pas pu être lus et ont été laissés tels quels.");

    /// <summary>The message shown when the database could not be read; {0} is why.</summary>
    public static string LoadFailed => Text(
        "Your lists could not be read: {0}",
        "Vos listes n’ont pas pu être lues : {0}");

    /// <summary>The message shown when a scheduled save failed; {0} is the list, {1} why.</summary>
    public static string SaveFailed => Text(
        "\"{0}\" could not be saved: {1}",
        "« {0} » n’a pas pu être enregistré : {1}");

    /// <summary>The message shown once the lists were read again after a refused save; {0} is why it was refused, as a sentence.</summary>
    public static string ChangedElsewhere => Text("{0} The lists were read again.", "{0} Les listes ont été relues.");

    /// <summary>The button of the Lists and Catalogs pages that reads them again from the database.</summary>
    public static string Refresh => Text("Refresh", "Actualiser");

    /// <summary>The Lists page's "new list" button.</summary>
    public static string NewList => Text("New list", "Nouvelle liste");

    /// <summary>The title of the dialog that names a new list.</summary>
    public static string NewListTitle => Text("New list", "Nouvelle liste");

    /// <summary>The placeholder of a list-name box.</summary>
    public static string ListNamePlaceholder => Text("List name", "Nom de la liste");

    /// <summary>The confirm button that creates something.</summary>
    public static string Create => Text("Create", "Créer");

    /// <summary>The menu entry and confirm button that renames something.</summary>
    public static string Rename => Text("Rename", "Renommer");

    /// <summary>The title of the dialog that renames a list.</summary>
    public static string RenameListTitle => Text("Rename the list", "Renommer la liste");

    /// <summary>The menu entry that duplicates a list.</summary>
    public static string Duplicate => Text("Duplicate", "Dupliquer");

    /// <summary>The menu entry and confirm button that deletes something.</summary>
    public static string Delete => Text("Delete", "Supprimer");

    /// <summary>The title of the dialog confirming a list deletion; {0} is the list.</summary>
    public static string DeleteListTitle => Text("Delete \"{0}\"?", "Supprimer « {0} » ?");

    /// <summary>The explanation of the dialog confirming a list deletion.</summary>
    public static string DeleteListMessage => Text(
        "The list is removed from this phone. Export it first if you want to keep a copy.",
        "La liste est retirée de ce téléphone. Exportez-la d’abord si vous voulez en garder une copie.");

    /// <summary>The accessible name of a list card's menu button; {0} is the list.</summary>
    public static string ListActionsFor => Text("Actions for {0}", "Actions pour {0}");

    /// <summary>The message after a list was deleted; {0} is the list.</summary>
    public static string ListDeleted => Text("\"{0}\" deleted.", "« {0} » a été supprimé.");

    /// <summary>The message after a list was duplicated; {0} is the copy.</summary>
    public static string ListDuplicated => Text("\"{0}\" created.", "« {0} » a été créé.");

    /// <summary>The message when a list could not be created; {0} is why.</summary>
    public static string CreateFailed => Text(
        "The list could not be created: {0}",
        "La liste n’a pas pu être créée : {0}");

    /// <summary>The message when a list could not be duplicated; {0} is why.</summary>
    public static string DuplicateFailed => Text(
        "The list could not be duplicated: {0}",
        "La liste n’a pas pu être dupliquée : {0}");

    /// <summary>The message when a list could not be renamed; {0} is why.</summary>
    public static string RenameFailed => Text(
        "The list could not be renamed: {0}",
        "La liste n’a pas pu être renommée : {0}");

    /// <summary>The message when a list could not be deleted; {0} is why.</summary>
    public static string DeleteFailed => Text(
        "The list could not be deleted: {0}",
        "La liste n’a pas pu être supprimée : {0}");

    /// <summary>The Checklist page's empty-state title.</summary>
    public static string EmptyListTitle => Text("This list is empty", "Cette liste est vide");

    /// <summary>The Checklist page's empty-state explanation.</summary>
    public static string EmptyListHint => Text(
        "Add a first category — \"Clothes\", \"Pharmacy\" — then the items under it.",
        "Ajoutez une première catégorie — « Vêtements », « Pharmacie » — puis les éléments qui vont dessous.");

    /// <summary>The edit-mode toggle's accessible name.</summary>
    public static string EditList => Text("Edit the list", "Modifier la liste");

    /// <summary>The accessible name of the Lists and Checklist pages' menu button.</summary>
    public static string MoreActions => Text("More actions", "Autres actions");

    /// <summary>The menu entry that unticks every item of the list or of a category.</summary>
    public static string UntickAll => Text("Untick everything", "Tout décocher");

    /// <summary>The menu entry that renames the open list.</summary>
    public static string RenameListMenu => Text("Rename the list", "Renommer la liste");

    /// <summary>The button that adds a category.</summary>
    public static string AddCategory => Text("Add a category", "Ajouter une catégorie");

    /// <summary>The title of the dialog that names a new category.</summary>
    public static string AddCategoryTitle => Text("New category", "Nouvelle catégorie");

    /// <summary>The placeholder of a category-name box.</summary>
    public static string CategoryNamePlaceholder => Text("Category name", "Nom de la catégorie");

    /// <summary>The title of the dialog that renames a category.</summary>
    public static string RenameCategoryTitle => Text("Rename the category", "Renommer la catégorie");

    /// <summary>The title of the dialog that renames an item.</summary>
    public static string RenameItemTitle => Text("Rename the item", "Renommer l’élément");

    /// <summary>The placeholder of an item-name box.</summary>
    public static string ItemPlaceholder => Text("Item name", "Nom de l’élément");

    /// <summary>The button that adds an item to a category.</summary>
    public static string AddItem => Text("Add an item", "Ajouter un élément");

    /// <summary>The accessible name of that button, and the title of the dialog it opens; the category's name goes in.</summary>
    public static string AddItemTo => Text("Add an item to {0}", "Ajouter un élément à {0}");

    /// <summary>The menu entry that moves something up.</summary>
    public static string MoveUp => Text("Move up", "Monter");

    /// <summary>The menu entry that moves something down.</summary>
    public static string MoveDown => Text("Move down", "Descendre");

    /// <summary>The title of the dialog confirming a non-empty category deletion; {0} is the category.</summary>
    public static string DeleteCategoryTitle => Text("Delete \"{0}\"?", "Supprimer « {0} » ?");

    /// <summary>The explanation of that dialog.</summary>
    /// <param name="items">How many items the category holds.</param>
    public static string DeleteCategoryMessage(int items) => Count(
        items,
        $"It still holds {items} item. You can undo this right after.",
        $"It still holds {items} items. You can undo this right after.",
        $"Elle contient encore {items} élément. Vous pourrez annuler juste après.",
        $"Elle contient encore {items} éléments. Vous pourrez annuler juste après.");

    /// <summary>The accessible name of a category's menu button; {0} is the category.</summary>
    public static string CategoryActionsFor => Text("Actions for {0}", "Actions pour {0}");

    /// <summary>The accessible name of an item's menu button; {0} is the item.</summary>
    public static string ItemActionsFor => Text("Actions for {0}", "Actions pour {0}");

    /// <summary>The accessible name of an item's trash button; {0} is the item.</summary>
    public static string DeleteItemFor => Text("Delete {0}", "Supprimer {0}");

    /// <summary>The message after something was deleted; {0} is what.</summary>
    public static string Deleted => Text("\"{0}\" deleted.", "« {0} » supprimé.");

    /// <summary>The message after a deletion was undone; {0} is what.</summary>
    public static string Restored => Text("\"{0}\" restored.", "« {0} » rétabli.");

    /// <summary>The snackbar action that puts a deletion back.</summary>
    public static string Undo => Text("Undo", "Annuler");

    /// <summary>The menu entry and button that exports a list.</summary>
    public static string Export => Text("Export as JSON", "Exporter en JSON");

    /// <summary>The title of the system picker that saves an exported list.</summary>
    public static string ExportPickerTitle => Text("Export the list", "Exporter la liste");

    /// <summary>The menu entry that imports lists.</summary>
    public static string Import => Text("Import lists", "Importer des listes");

    /// <summary>The empty state's import button.</summary>
    public static string ImportFromFile => Text("Import from a file", "Importer depuis un fichier");

    /// <summary>The title of the system picker that opens lists to import.</summary>
    public static string ImportPickerTitle => Text("Import lists", "Importer des listes");

    /// <summary>The name of the JSON file type in the pickers.</summary>
    public static string JsonFileType => Text("JSON list", "Liste JSON");

    /// <summary>The message after an export; {0} is the list, {1} the file written.</summary>
    public static string Exported => Text("\"{0}\" exported as {1}.", "« {0} » a été exporté dans {1}.");

    /// <summary>The message when an export failed; {0} is why.</summary>
    public static string ExportFailed => Text(
        "The list could not be exported: {0}",
        "La liste n’a pas pu être exportée : {0}");

    /// <summary>The message after one list was imported; {0} is the list.</summary>
    public static string ImportedOne => Text("\"{0}\" imported.", "« {0} » a été importée.");

    /// <summary>The message after several lists were imported.</summary>
    /// <param name="lists">How many.</param>
    public static string ImportedMany(int lists) => Count(
        lists,
        $"{lists} list imported.",
        $"{lists} lists imported.",
        $"{lists} liste importée.",
        $"{lists} listes importées.");

    /// <summary>The message when the system picker could not be shown; {0} is why.</summary>
    public static string PickFailed => Text("The files could not be chosen: {0}", "Les fichiers n’ont pas pu être choisis : {0}");

    /// <summary>The message about one file that could not be imported; {0} is the file, {1} why.</summary>
    public static string ImportRefused => Text("{0} could not be imported: {1}", "{0} n’a pas pu être importé : {1}");

    /// <summary>The message about several files that could not be imported.</summary>
    /// <param name="files">How many.</param>
    public static string ImportRefusedMany(int files) => Count(
        files,
        $"{files} file could not be imported — it is not a list this app can read.",
        $"{files} files could not be imported — they are not lists this app can read.",
        $"{files} fichier n’a pas pu être importé — ce n’est pas une liste que cette application peut lire.",
        $"{files} fichiers n’ont pas pu être importés — ce ne sont pas des listes que cette application peut lire.");

    /// <summary>The Settings page's header, and the menu entry that opens it.</summary>
    public static string SettingsHeader => Text("Settings", "Paramètres");

    /// <summary>The theme section's title.</summary>
    public static string ThemeSection => Text("Theme", "Thème");

    /// <summary>The theme choice that follows the phone.</summary>
    public static string ThemeSystem => Text(
        "System — follow the phone's dark mode",
        "Système — comme le téléphone");

    /// <summary>The light theme choice.</summary>
    public static string ThemeLight => Text("Light", "Clair");

    /// <summary>The dark theme choice.</summary>
    public static string ThemeDark => Text("Dark", "Sombre");

    /// <summary>The language section's title.</summary>
    public static string LanguageSection => Text("Language", "Langue");

    /// <summary>The English language, in English whatever the current one: whoever needs it can read it.</summary>
    public const string English = "English";

    /// <summary>The French language, in French whatever the current one.</summary>
    public const string French = "Français";

    /// <summary>The database section's title.</summary>
    public static string DatabaseSection => Text("Database", "Base de données");

    /// <summary>The label of the switch between the two databases, and its accessible name.</summary>
    public static string DatabaseToggle => Text("Use a remote database", "Utiliser une base de données distante");

    /// <summary>What the switch says while the lists are on the phone.</summary>
    public static string DatabaseLocal => Text("On this phone", "Sur ce téléphone");

    /// <summary>What the switch says while the lists are on a server.</summary>
    public static string DatabaseRemote => Text("Remote (PostgreSQL)", "Distante (PostgreSQL)");

    /// <summary>What to know about the lists on the phone.</summary>
    public static string DatabaseLocalHint => Text(
        "Your lists are in this app's private storage on the phone. Uninstalling the app deletes them: export what you want to keep.",
        "Vos listes sont dans l’espace privé de cette application, sur le téléphone. Désinstaller l’application les supprime : exportez ce que vous voulez garder.");

    /// <summary>The about section's title.</summary>
    public static string AboutSection => Text("About", "À propos");

    /// <summary>The version line; {0} is the version.</summary>
    public const string VersionLine = AppName + " {0}";

    /// <summary>What the app is compatible with.</summary>
    public static string AboutHint => Text(
        "Lists are exported in exactly the format Enigma.Tasks and the Listes web app read and write. Colours from Enigma.Avalonia.",
        "Les listes sont exportées exactement au format que lisent et écrivent Enigma.Tasks et l’application web Listes. Couleurs d’Enigma.Avalonia.");

    /* ------------------------------------------------------------------ catalogs */

    /// <summary>The Catalogs page's header, and the Lists page's button that opens it.</summary>
    public static string CatalogsHeader => Text("Catalogs", "Catalogues");

    /// <summary>The Catalogs page's empty-state title.</summary>
    public static string NoCatalogsTitle => Text("No catalogs yet", "Aucun catalogue");

    /// <summary>The Catalogs page's empty-state explanation: what catalogs are for.</summary>
    public static string NoCatalogsHint => Text(
        "A catalog holds everything you might ever need — all you could pack for a holiday — and you build a list from it by picking what you need this time.",
        "Un catalogue contient tout ce dont vous pourriez avoir besoin — tout ce qu’on peut emporter en vacances — et vous en tirez une liste en choisissant ce qu’il vous faut cette fois.");

    /// <summary>The Catalogs page's "new catalog" button.</summary>
    public static string NewCatalog => Text("New catalog", "Nouveau catalogue");

    /// <summary>The title of the dialog that names a new catalog.</summary>
    public static string NewCatalogTitle => Text("New catalog", "Nouveau catalogue");

    /// <summary>The placeholder of a catalog-name box.</summary>
    public static string CatalogNamePlaceholder => Text("Catalog name", "Nom du catalogue");

    /// <summary>The title of the dialog that renames a catalog, and the editor's menu entry.</summary>
    public static string RenameCatalogTitle => Text("Rename the catalog", "Renommer le catalogue");

    /// <summary>The Catalogs page's import button.</summary>
    public static string ImportCatalogs => Text("Import catalogs", "Importer des catalogues");

    /// <summary>A catalog card's item count.</summary>
    /// <param name="items">How many items.</param>
    public static string ItemCount(int items) => Count(
        items,
        $"{items} item",
        $"{items} items",
        $"{items} élément",
        $"{items} éléments");

    /// <summary>The accessible name of a catalog card's menu button; {0} is the catalog.</summary>
    public static string CatalogActionsFor => Text("Actions for {0}", "Actions pour {0}");

    /// <summary>The title of the dialog that confirms a catalog's deletion; {0} is the catalog.</summary>
    public static string DeleteCatalogTitle => Text("Delete \"{0}\"?", "Supprimer « {0} » ?");

    /// <summary>The body of the dialog that confirms a catalog's deletion.</summary>
    public static string DeleteCatalogMessage => Text(
        "The catalog is removed from this phone; lists built from it stay. Export it first if you want to keep a copy.",
        "Le catalogue est retiré de ce téléphone ; les listes qui en viennent restent. Exportez-le d’abord si vous voulez en garder une copie.");

    /// <summary>The catalog editor's empty-state title.</summary>
    public static string EmptyCatalogTitle => Text("This catalog is empty", "Ce catalogue est vide");

    /// <summary>The catalog editor's empty-state explanation.</summary>
    public static string EmptyCatalogHint => Text(
        "Add a first category — \"Clothes\", \"Papers\" — then everything that could go under it.",
        "Ajoutez une première catégorie — « Vêtements », « Papiers » — puis tout ce qui pourrait aller dessous.");

    /// <summary>The message shown when a catalog could not be created; {0} is why.</summary>
    public static string CatalogCreateFailed => Text(
        "The catalog could not be created: {0}",
        "Le catalogue n’a pas pu être créé : {0}");

    /// <summary>The message shown when a catalog could not be duplicated; {0} is why.</summary>
    public static string CatalogDuplicateFailed => Text(
        "The catalog could not be duplicated: {0}",
        "Le catalogue n’a pas pu être dupliqué : {0}");

    /// <summary>The message shown when a catalog could not be renamed; {0} is why.</summary>
    public static string CatalogRenameFailed => Text(
        "The catalog could not be renamed: {0}",
        "Le catalogue n’a pas pu être renommé : {0}");

    /// <summary>The message shown when a catalog could not be deleted; {0} is why.</summary>
    public static string CatalogDeleteFailed => Text(
        "The catalog could not be deleted: {0}",
        "Le catalogue n’a pas pu être supprimé : {0}");

    /// <summary>The message shown when a catalog could not be exported; {0} is why.</summary>
    public static string CatalogExportFailed => Text(
        "The catalog could not be exported: {0}",
        "Le catalogue n’a pas pu être exporté : {0}");

    /// <summary>The message shown once one file was imported as a catalog; {0} is the catalog.</summary>
    public static string CatalogImportedOne => Text(
        "\"{0}\" imported as a catalog.",
        "« {0} » a été importé comme catalogue.");

    /// <summary>The message shown once several files were imported as catalogs.</summary>
    /// <param name="catalogs">How many.</param>
    public static string CatalogImportedMany(int catalogs) => Count(
        catalogs,
        $"{catalogs} catalog imported.",
        $"{catalogs} catalogs imported.",
        $"{catalogs} catalogue importé.",
        $"{catalogs} catalogues importés.");

    /* ------------------------------------------------------- lists from catalogs */

    /// <summary>The Lists page's "+" menu entry that creates an empty list.</summary>
    public static string EmptyList => Text("Empty list", "Liste vide");

    /// <summary>The Lists page's "+" menu entry that builds a list from a catalog.</summary>
    public static string FromCatalog => Text("From a catalog…", "Depuis un catalogue…");

    /// <summary>The Lists page's empty-state button that builds a list from a catalog.</summary>
    public static string NewListFromCatalog => Text("New list from a catalog", "Nouvelle liste depuis un catalogue");

    /// <summary>The header of the page that chooses the catalog to pick from.</summary>
    public static string ChooseCatalogHeader => Text("Choose a catalog", "Choisir un catalogue");

    /// <summary>The catalog chooser's empty-state explanation.</summary>
    public static string ChooseCatalogEmptyHint => Text(
        "Make a catalog first — everything you might ever need — then build your lists from it.",
        "Créez d’abord un catalogue — tout ce dont vous pourriez avoir besoin — puis tirez-en vos listes.");

    /// <summary>The catalog chooser's empty-state button, which opens the Catalogs page.</summary>
    public static string OpenCatalogs => Text("Open Catalogs", "Ouvrir les catalogues");

    /// <summary>The line under the picker's title; {0} is the catalog picked from.</summary>
    public static string FromCatalogCaption => Text("from {0}", "depuis {0}");

    /// <summary>The accessible name of a picker card's select-all checkbox; {0} is the category.</summary>
    public static string SelectAllIn => Text("Select every item in {0}", "Sélectionner tous les éléments de {0}");

    /* ------------------------------------------------- catalogs and existing lists */

    /// <summary>A list card's menu entry that copies the list into a new catalog.</summary>
    public static string SaveAsCatalog => Text("Save as catalog", "Enregistrer comme catalogue");

    /// <summary>The message shown once a list was saved as a catalog; {0} is the catalog.</summary>
    public static string CatalogCreated => Text("Catalog \"{0}\" created.", "Catalogue « {0} » créé.");

    /// <summary>The Checklist page's menu entry that adds items picked in a catalog.</summary>
    public static string AddFromCatalog => Text("Add from a catalog…", "Ajouter depuis un catalogue…");

    /// <summary>The picker's title when adding to a list; {0} is the list.</summary>
    public static string AddToListTitle => Text("Add to {0}", "Ajouter à {0}");

    /// <summary>The picker's confirm button when adding to a list.</summary>
    public static string Add => Text("Add", "Ajouter");

    /// <summary>The caption of a picker row whose item the list already holds.</summary>
    public static string InTheList => Text("in the list", "dans la liste");

    /// <summary>The message shown once items were added from a catalog.</summary>
    /// <param name="items">How many.</param>
    public static string ItemsAdded(int items) => Count(
        items,
        $"{items} item added.",
        $"{items} items added.",
        $"{items} élément ajouté.",
        $"{items} éléments ajoutés.");

    /* ------------------------------------------------- the remote database */

    /// <summary>The Remote database page's header.</summary>
    public static string RemoteHeader => Text("Remote database", "Base de données distante");

    /// <summary>The Settings page's button that opens the Remote database page.</summary>
    public static string RemoteOpen => Text("Set up", "Configurer");

    /// <summary>What the remote database is for.</summary>
    public static string RemoteHint => Text(
        "Your lists are in a PostgreSQL database you set up, shared between your devices and with the people who use the same one.",
        "Vos listes sont dans une base de données PostgreSQL que vous avez mise en place, partagée entre vos appareils et avec les personnes qui utilisent la même.");

    /// <summary>A saved connection; {0} is the user, {1} the server, {2} the database.</summary>
    public const string RemoteSummary = "{0}@{1}/{2}";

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
        "Leave %password% where the password goes: the password itself is typed below and kept by the phone's secure storage, never in this text. A postgresql:// address pasted here is rewritten this way.",
        "Laissez %password% à la place du mot de passe : il se saisit plus bas et il est conservé dans le stockage sécurisé du téléphone, jamais dans ce texte. Une adresse postgresql:// collée ici est réécrite de cette façon.");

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

    /// <summary>The message shown once the connection was saved.</summary>
    public static string RemoteSaved => Text("Connection saved.", "Connexion enregistrée.");

    /// <summary>The message shown when it was not, and nothing says why.</summary>
    public static string RemoteFailed => Text("The connection was not saved.", "La connexion n’a pas été enregistrée.");

    /// <summary>What a pasted string held that has no equivalent; {0} is the names.</summary>
    public static string RemoteIgnored => Text("Not carried over: {0}.", "Non repris : {0}.");

    /// <summary>The warning when a pasted string asks for less than a checked certificate.</summary>
    public static string RemoteServerNotChecked => Text(
        "The server's identity will not be checked: see SSL Mode in the connection string.",
        "L’identité du serveur ne sera pas vérifiée : voyez SSL Mode dans la chaîne de connexion.");

    /// <summary>The message when a connection stays because its password could not be deleted; {0} says why.</summary>
    public static string RemoteNotRemoved => Text(
        "Nothing was removed: the password is still stored. {0}",
        "Rien n’a été retiré : le mot de passe est toujours enregistré. {0}");

    /// <summary>The status when there is no connection.</summary>
    public static string RemoteNotSetUp => Text("Not set up yet.", "Pas encore configurée.");

    /// <summary>The status when the password survives a restart.</summary>
    public static string RemotePasswordKept => Text(
        "The password is kept by the phone's secure storage.",
        "Le mot de passe est conservé dans le stockage sécurisé du téléphone.");

    /// <summary>The status when it does not.</summary>
    public static string RemotePasswordNotKept => Text(
        "The password is not kept: it is asked again after a restart.",
        "Le mot de passe n’est pas conservé : il est redemandé après un redémarrage.");

    /// <summary>The question asked before the connection is forgotten.</summary>
    public static string RemoteRemoveTitle => Text("Remove the connection?", "Retirer la connexion ?");

    /// <summary>What forgetting the connection does.</summary>
    public static string RemoteRemoveMessage => Text(
        "The saved connection and its password are deleted from this phone. The database itself is not touched.",
        "La connexion enregistrée et son mot de passe sont supprimés de ce téléphone. La base de données elle-même n’est pas modifiée.");

    /* ------------------------------------------------------- backup */

    /// <summary>What a backup is, and what importing one does.</summary>
    public static string BackupHint => Text(
        "One JSON file holds every list and catalog of the database in use. Importing adds them to the database in use and replaces nothing — it is also how lists move between this phone and the remote database.",
        "Un seul fichier JSON contient toutes les listes et tous les catalogues de la base de données utilisée. L’importer les ajoute à la base utilisée et ne remplace rien — c’est aussi ainsi que les listes passent de ce téléphone à la base distante, et inversement.");

    /// <summary>The button that writes everything to a file.</summary>
    public static string BackupExport => Text("Export everything", "Tout exporter");

    /// <summary>The button that adds a backup.</summary>
    public static string BackupImport => Text("Import a backup", "Importer une sauvegarde");

    /// <summary>The message after an export.</summary>
    /// <param name="lists">How many lists.</param>
    /// <param name="catalogs">How many catalogs.</param>
    public static string BackupExported(int lists, int catalogs) => Text(
        $"{ListsAndCatalogs(lists, catalogs)} exported.",
        $"{ListsAndCatalogs(lists, catalogs)} exportés.");

    /// <summary>The message when an export failed; {0} is why.</summary>
    public static string BackupExportFailed => Text(
        "The backup could not be written: {0}",
        "La sauvegarde n’a pas pu être écrite : {0}");

    /// <summary>The message after an import.</summary>
    /// <param name="lists">How many lists.</param>
    /// <param name="catalogs">How many catalogs.</param>
    public static string BackupImported(int lists, int catalogs) => Text(
        $"{ListsAndCatalogs(lists, catalogs)} added.",
        $"{ListsAndCatalogs(lists, catalogs)} ajoutés.");

    /// <summary>The message about a file that could not be imported; {0} is the file, {1} why.</summary>
    public static string BackupRefused => Text("{0} could not be imported: {1}", "{0} n’a pas pu être importé : {1}");

    /* ------------------------------------------------------- sharing */

    // Lists and catalogs are shared alike, and every sentence here suits both.

    /// <summary>The menu entry of a list's or a catalog's card that shares it.</summary>
    public static string ShareMenu => Text("Share…", "Partager…");

    /// <summary>The button that shares it.</summary>
    public static string Share => Text("Share", "Partager");

    /// <summary>The hint in the box that asks who to share with.</summary>
    public static string SharePlaceholder => Text("Their name", "Son nom");

    /// <summary>The menu entry, and the button, that take a list back from everybody.</summary>
    public static string StopSharing => Text("Stop sharing", "Ne plus partager");

    /// <summary>The menu entry, and the button, that leave somebody else's list or catalog.</summary>
    public static string Leave => Text("Leave", "Quitter");

    /// <summary>The title of the dialog that asks who to share with; {0} is the list.</summary>
    public static string ShareWith => Text("Share \"{0}\" with", "Partager « {0} » avec");

    /// <summary>The message once a list is shared; {0} is the list, {1} everybody it is shared with.</summary>
    public static string SharedWith => Text(
        "\"{0}\" is now shared with {1}.",
        "« {0} » est maintenant partagé avec {1}.");

    /// <summary>The message when it already was; {0} is the list, {1} the name as typed.</summary>
    public static string AlreadyShared => Text(
        "\"{0}\" is already shared with {1}.",
        "« {0} » est déjà partagé avec {1}.");

    /// <summary>The message when nobody has that name; {0} is the name as typed.</summary>
    public static string ShareUnknown => Text(
        "Nobody called \"{0}\" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.",
        "Personne ne s’appelle « {0} » dans cette base de données. Un nom y apparaît quand cette personne a ouvert Enigma.Tasks sous ce nom, sur la même base de données distante.");

    /// <summary>The message when the name typed is one's own.</summary>
    public static string ShareSelf => Text(
        "That is you: type the other person's name.",
        "C’est vous : saisissez le nom de l’autre personne.");

    /// <summary>The message when the list or the catalog is somebody else's.</summary>
    public static string ShareNotOwner => Text(
        "Only the person who shared it can share it further.",
        "Seule la personne qui l’a partagé peut le partager davantage.");

    /// <summary>The caption of one's own list that others have too; {0} is who.</summary>
    public static string SharedWithCaption => Text("Shared with {0}", "Partagé avec {0}");

    /// <summary>The caption of somebody else's list; {0} is who shared it.</summary>
    public static string SharedByCaption => Text("Shared by {0}", "Partagé par {0}");

    /// <summary>The title of the dialog that confirms taking a list back; {0} is the list.</summary>
    public static string StopSharingTitle => Text("Stop sharing \"{0}\"?", "Ne plus partager « {0} » ?");

    /// <summary>The explanation of that dialog; {0} is everybody it is shared with.</summary>
    public static string StopSharingMessage => Text(
        "{0} will no longer see it. It stays with you.",
        "Plus d’accès pour {0}. Vous le gardez.");

    /// <summary>The message when a list could not be taken back, being somebody else's or gone; {0} is the list.</summary>
    public static string NotYours => Text("\"{0}\" is not yours any more.", "« {0} » n’est plus à vous.");

    /// <summary>The title of the dialog that confirms leaving a list; {0} is the list.</summary>
    public static string LeaveTitle => Text("Leave \"{0}\"?", "Quitter « {0} » ?");

    /// <summary>The explanation of that dialog; {0} is who the list belongs to.</summary>
    public static string LeaveMessage => Text(
        "You will no longer see it. It stays with {0}, who shared it.",
        "Vous ne le verrez plus. {0}, qui l’a partagé, le garde.");

    /// <summary>The message once a list was left; {0} is the list.</summary>
    public static string ListLeft => Text("You left \"{0}\".", "Vous avez quitté « {0} ».");

    /// <summary>The message when a list could not be left; {0} is the list, {1} why.</summary>
    public static string LeaveFailed => Text("\"{0}\" could not be left: {1}", "« {0} » n’a pas pu être quitté : {1}");

    /* ------------------------------------------------------- over a text box */

    // What Avalonia offers over a selection, in English unless it is told otherwise.

    /// <summary>Cuts the selected text.</summary>
    public static string CutText => Text("Cut", "Couper");

    /// <summary>Copies the selected text.</summary>
    public static string CopyText => Text("Copy", "Copier");

    /// <summary>Pastes the clipboard's text.</summary>
    public static string PasteText => Text("Paste", "Coller");

    /* ------------------------------------------------------- the phone's keystore */

    // Why a password could not be kept, for the sentence that says that it was not.

    /// <summary>The keystore answered nothing.</summary>
    public static string KeystoreEncryptedNothing => Text(
        "The Android Keystore did not encrypt the password.",
        "Le Keystore d’Android n’a pas chiffré le mot de passe.");

    /// <summary>The keystore answered an error; {0} is which.</summary>
    public static string KeystoreRefused => Text("The Android Keystore refused: {0}", "Le Keystore d’Android a refusé : {0}");

    /// <summary>The phone cannot encrypt this way.</summary>
    public static string KeystoreNoCipher => Text(
        "This phone has no AES-GCM cipher.",
        "Ce téléphone n’a pas de chiffrement AES-GCM.");

    /// <summary>The phone has no keystore.</summary>
    public static string KeystoreMissing => Text(
        "This phone has no Android Keystore.",
        "Ce téléphone n’a pas de Keystore Android.");

    /// <summary>The phone cannot make this kind of key.</summary>
    public static string KeystoreNoKeyGenerator => Text(
        "This phone cannot create an AES key.",
        "Ce téléphone ne peut pas créer de clé AES.");

    /// <summary>The keystore made no key.</summary>
    public static string KeystoreNoKey => Text(
        "The Android Keystore did not create a key.",
        "Le Keystore d’Android n’a pas créé de clé.");

    private static string ListsAndCatalogs(int lists, int catalogs)
        => Count(lists, $"{lists} list", $"{lists} lists", $"{lists} liste", $"{lists} listes") +
            Text(" and ", " et ") +
            Count(catalogs, $"{catalogs} catalog", $"{catalogs} catalogs", $"{catalogs} catalogue", $"{catalogs} catalogues");
}
