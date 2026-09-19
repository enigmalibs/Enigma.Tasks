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

    /* -------------------------------------------------------------------- settings */

    /// <summary>Title of the preferences page.</summary>
    public const string SettingsTitle = "Paramètres";

    /* ---------------------------------------------------------------------- errors */

    /// <summary>Title of the notification shown when the workspace could not be read.</summary>
    public const string WorkspaceProblemTitle = "Fichiers illisibles";

    /// <summary>Title of the notification shown when a list could not be written.</summary>
    public const string SaveFailedTitle = "Enregistrement impossible";
}
