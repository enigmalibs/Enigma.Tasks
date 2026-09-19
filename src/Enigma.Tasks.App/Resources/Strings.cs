namespace Enigma.Tasks.App.Resources;

/// <summary>
/// Every word the application shows, in one place.
/// </summary>
/// <remarks>
/// The interface is French because the lists, the household using them and the web app this one
/// replaces are. Keeping the strings together rather than scattered through the XAML is what
/// makes that a one-file decision rather than a rewrite — the same choice the web app made with
/// its <c>STRINGS</c> object.
/// </remarks>
public static class Strings
{
    /// <summary>The application's name.</summary>
    public const string AppName = "Listes";

    /* ------------------------------------------------------------------ navigation */

    /// <summary>The rail entry for the open list.</summary>
    public const string PageChecklist = "Liste";

    /// <summary>The rail entry for the library.</summary>
    public const string PageLists = "Listes";

    /// <summary>The rail entry for the preferences.</summary>
    public const string PageSettings = "Paramètres";

    /* ----------------------------------------------------------------------- lists */

    /// <summary>Title of the library page.</summary>
    public const string ListsTitle = "Mes listes";

    /// <summary>What the library page says when the workspace is empty.</summary>
    public const string ListsEmptyTitle = "Aucune liste";

    /// <summary>What to do about an empty workspace.</summary>
    public const string ListsEmptyHint =
        "Créez une liste, ou ouvrez un fichier enregistré depuis l’application web.";

    /// <summary>The name a new list gets.</summary>
    public const string NewListName = "Nouvelle liste";

    /* ------------------------------------------------------------------- checklist */

    /// <summary>What the checklist page says when no list is open.</summary>
    public const string NoListTitle = "Aucune liste ouverte";

    /// <summary>What to do about it.</summary>
    public const string NoListHint = "Choisissez une liste dans « Listes », ou créez-en une.";

    /// <summary>Label of the command that ticks everything.</summary>
    public const string CheckAll = "Tout cocher";

    /// <summary>Label of the command that unticks everything — the one that reuses a list.</summary>
    public const string UncheckAll = "Tout décocher";

    /// <summary>Label of the control that folds a category.</summary>
    public const string Collapse = "Replier";

    /// <summary>Label of the control that unfolds a category.</summary>
    public const string Expand = "Déplier";

    /// <summary>Label of the menu holding a category's actions.</summary>
    public const string CategoryActions = "Actions de la catégorie";

    /// <summary>What an empty category says.</summary>
    public const string EmptyCategory = "Cette catégorie est vide.";

    /// <summary>Title of the empty-list state.</summary>
    public const string EmptyListTitle = "Liste vide";

    /// <summary>What to do about an empty list.</summary>
    public const string EmptyListHint = "Ajoutez une première catégorie pour commencer.";

    /* ------------------------------------------------------------------ edit mode */

    /// <summary>Label of the control that turns editing on.</summary>
    public const string EditOn = "Modifier la liste";

    /// <summary>Label of the control that turns editing off.</summary>
    public const string EditOff = "Terminer les modifications";

    /// <summary>Label of the command that undoes the last deletion.</summary>
    public const string Undo = "Annuler la suppression";

    /// <summary>Label of the command that adds a category.</summary>
    public const string AddCategory = "Ajouter une catégorie";

    /// <summary>Label of the command that adds an item.</summary>
    public const string AddItem = "Ajouter un élément";

    /// <summary>Placeholder of the quick-add box.</summary>
    public const string AddItemPlaceholder = "Ajouter un élément…";

    /// <summary>Label of the command that renames the list.</summary>
    public const string RenameList = "Renommer la liste";

    /// <summary>Label of the command that renames a category.</summary>
    public const string RenameCategory = "Renommer la catégorie";

    /// <summary>Label of the command that renames an item.</summary>
    public const string RenameItem = "Renommer l’élément";

    /// <summary>Label of the command that deletes a category.</summary>
    public const string DeleteCategory = "Supprimer la catégorie";

    /// <summary>Label of the command that deletes an item.</summary>
    public const string DeleteItem = "Supprimer l’élément";

    /// <summary>Tooltip of an item's drag handle.</summary>
    public const string DragItem = "Déplacer l’élément (glisser), ou utiliser les flèches";

    /// <summary>Tooltip of a category's drag handle.</summary>
    public const string DragCategory = "Déplacer la catégorie (glisser), ou utiliser les flèches";

    /// <summary>Label of the command that moves something up.</summary>
    public const string MoveUp = "Monter";

    /// <summary>Label of the command that moves something down.</summary>
    public const string MoveDown = "Descendre";

    /// <summary>Title of the category delete confirmation.</summary>
    public const string ConfirmDeleteCategoryTitle = "Supprimer cette catégorie ?";

    /// <summary>Title of the notification announcing a deletion.</summary>
    public const string DeletedTitle = "Supprimé";

    /// <summary>The name a new category gets.</summary>
    public const string NewCategoryName = "Nouvelle catégorie";

    /* -------------------------------------------------------------------- settings */

    /// <summary>Title of the preferences page.</summary>
    public const string SettingsTitle = "Paramètres";


    /* --------------------------------------------------------------- file actions */

    /// <summary>Label of the command that creates a list.</summary>
    public const string NewList = "Nouvelle liste";

    /// <summary>Label of the command that reads a list from a file.</summary>
    public const string OpenFile = "Ouvrir un fichier…";

    /// <summary>Title of the open dialog.</summary>
    public const string OpenFileTitle = "Ouvrir une liste";

    /// <summary>Label of the command that reads a pasted list.</summary>
    public const string PasteList = "Coller une liste…";

    /// <summary>Label of the command that shows the workspace folder.</summary>
    public const string RevealFolder = "Ouvrir le dossier";

    /// <summary>Label of the command that re-reads the workspace folder.</summary>
    public const string Refresh = "Actualiser";

    /// <summary>Label of the command that opens a list.</summary>
    public const string Open = "Ouvrir";

    /// <summary>Label of the command that copies a list.</summary>
    public const string Duplicate = "Dupliquer";

    /// <summary>Label of the command that renames a list.</summary>
    public const string Rename = "Renommer…";

    /// <summary>Label of the command that writes a list as JSON.</summary>
    public const string ExportJson = "Exporter en JSON…";

    /// <summary>Label of the command that writes a list as Markdown.</summary>
    public const string ExportMarkdown = "Exporter en Markdown…";

    /// <summary>Title of the JSON export dialog.</summary>
    public const string ExportJsonTitle = "Exporter la liste en JSON";

    /// <summary>Title of the Markdown export dialog.</summary>
    public const string ExportMarkdownTitle = "Exporter la liste en Markdown";

    /// <summary>Label of the command that deletes a list.</summary>
    public const string Delete = "Supprimer…";

    /// <summary>Label of the menu holding a list's actions.</summary>
    public const string ListActions = "Actions de la liste";

    /* --------------------------------------------------------------- file filters */

    /// <summary>The picker entry covering both formats.</summary>
    public const string FileTypeLists = "Listes (JSON ou Markdown)";

    /// <summary>The picker entry for the application's own format.</summary>
    public const string FileTypeJson = "Liste JSON";

    /// <summary>The picker entry for Markdown.</summary>
    public const string FileTypeMarkdown = "Liste Markdown";

    /* -------------------------------------------------------------------- dialogs */

    /// <summary>Title of the rename dialog.</summary>
    public const string RenameListTitle = "Renommer la liste";

    /// <summary>Title of the paste dialog.</summary>
    public const string PasteTitle = "Coller une liste";

    /// <summary>What the paste dialog explains.</summary>
    public const string PasteHint =
        "Collez une liste écrite en Markdown — « # Titre », « ## Catégorie », « - [ ] élément » — " +
        "ou le contenu d’un fichier JSON de l’application.";

    /// <summary>Placeholder of the paste box.</summary>
    public const string PastePlaceholder = "# Ma liste\n\n## Une catégorie\n\n- [ ] Un élément";

    /// <summary>Title of the delete confirmation.</summary>
    public const string ConfirmDeleteListTitle = "Supprimer cette liste ?";

    /// <summary>Label of the button that confirms a deletion.</summary>
    public const string ConfirmDelete = "Supprimer";

    /// <summary>Label of the button that cancels.</summary>
    public const string Cancel = "Annuler";

    /// <summary>Label of the button that confirms.</summary>
    public const string Ok = "OK";

    /// <summary>Label of the button that imports.</summary>
    public const string Import = "Importer";

    /* ---------------------------------------------------------------- notifications */

    /// <summary>Title of a notification announcing something went well.</summary>
    public const string DoneTitle = "C’est fait";

    /// <summary>Title of a notification announcing a file could not be read.</summary>
    public const string ImportFailedTitle = "Importation impossible";

    /// <summary>Title of a notification announcing a file could not be written.</summary>
    public const string ExportFailedTitle = "Exportation impossible";

    /// <summary>Title of a notification announcing a list could not be deleted.</summary>
    public const string DeleteFailedTitle = "Suppression impossible";

    /// <summary>Header of the theme card.</summary>
    public const string ThemeHeader = "Thème";

    /// <summary>Description of the theme card.</summary>
    public const string ThemeDescription = "Clair, sombre, ou celui du système.";

    /// <summary>Label of the theme that follows the operating system.</summary>
    public const string ThemeSystem = "Système";

    /// <summary>Label of the dark theme.</summary>
    public const string ThemeDark = "Sombre";

    /// <summary>Label of the light theme.</summary>
    public const string ThemeLight = "Clair";

    /// <summary>Header of the workspace card.</summary>
    public const string WorkspaceHeader = "Dossier des listes";

    /// <summary>Description of the workspace card.</summary>
    public const string WorkspaceDescription =
        "Chaque liste est un fichier .json dans ce dossier. Placez-le dans un dossier synchronisé " +
        "pour retrouver vos listes sur une autre machine.";

    /// <summary>Label of the command that picks another workspace folder.</summary>
    public const string ChangeFolder = "Changer…";

    /// <summary>Title of the folder picker.</summary>
    public const string ChooseFolderTitle = "Choisir le dossier des listes";

    /// <summary>Header of the preferences-file card.</summary>
    public const string SettingsFileHeader = "Fichier de préférences";

    /// <summary>Header of the about card.</summary>
    public const string AboutHeader = "À propos";

    /// <summary>Header of the format card.</summary>
    public const string FormatHeader = "Format des fichiers";

    /// <summary>Description of the format card.</summary>
    public const string FormatDescription =
        "Les listes sont enregistrées au format JSON de l’application web Listes (schemaVersion 1), " +
        "à l’octet près : un fichier écrit ici s’ouvre là-bas, et inversement. L’import et l’export " +
        "acceptent aussi le Markdown « # Titre / ## Catégorie / - [ ] élément ».";

    /* ---------------------------------------------------------------------- errors */

    /// <summary>Title of the notification shown when the workspace could not be read.</summary>
    public const string WorkspaceProblemTitle = "Fichiers illisibles";

    /// <summary>Title of the notification shown when a list could not be written.</summary>
    public const string SaveFailedTitle = "Enregistrement impossible";
}
