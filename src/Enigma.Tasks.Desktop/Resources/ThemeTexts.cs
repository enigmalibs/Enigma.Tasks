using System.Collections.Generic;

namespace Enigma.Tasks.Desktop.Resources;

/// <summary>
/// The French of what Avalonia's Fluent theme says by itself, in English unless it is told otherwise.
/// </summary>
public static class ThemeTexts
{
    /// <summary>
    /// Gets the French texts, by the key of the theme resource each one takes the place of.
    /// </summary>
    public static IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string>
    {
        // Over a text box.
        ["StringTextFlyoutCutText"] = "Couper",
        ["StringTextFlyoutCopyText"] = "Copier",
        ["StringTextFlyoutPasteText"] = "Coller",

        // Over a scroll bar.
        ["StringScrollBarScrollHere"] = "Défiler jusqu’ici",
        ["StringScrollBarTop"] = "Haut",
        ["StringScrollBarBottom"] = "Bas",
        ["StringScrollBarPageUp"] = "Page précédente",
        ["StringScrollBarPageDown"] = "Page suivante",
        ["StringScrollBarScrollUp"] = "Défiler vers le haut",
        ["StringScrollBarScrollDown"] = "Défiler vers le bas",
        ["StringScrollBarLeftEdge"] = "Bord gauche",
        ["StringScrollBarRightEdge"] = "Bord droit",
        ["StringScrollBarPageLeft"] = "Page à gauche",
        ["StringScrollBarPageRight"] = "Page à droite",
        ["StringScrollBarScrollLeft"] = "Défiler vers la gauche",
        ["StringScrollBarScrollRight"] = "Défiler vers la droite",

        // The file dialogs Avalonia draws itself where the system has none.
        ["StringManagedFileChooserFileNamePlaceholder"] = "Nom du fichier",
        ["StringManagedFileChooserShowHiddenFilesText"] = "Afficher les fichiers cachés",
        ["StringManagedFileChooserOkText"] = "OK",
        ["StringManagedFileChooserCancelText"] = "Annuler",
        ["StringManagedFileChooserNameColumn"] = "Nom",
        ["StringManagedFileChooserDateModifiedColumn"] = "Modifié le",
        ["StringManagedFileChooserTypeColumn"] = "Type",
        ["StringManagedFileChooserSizeColumn"] = "Taille",
        ["StringManagedFileChooserOverwritePromptFileAlreadyExistsText"] = "{0} existe déjà. Voulez-vous le remplacer\u00A0?",
        ["StringManagedFileChooserOverwritePromptConfirmText"] = "Oui",
        ["StringManagedFileChooserOverwritePromptCancelText"] = "Non",
    };
}
