using System.Globalization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.App.Resources;

/// <summary>
/// The sentences that take a value — kept beside <see cref="Strings"/>, in the same one place a
/// translation would touch.
/// </summary>
public static class Messages
{
    /// <summary>
    /// Says a list was added to the workspace.
    /// </summary>
    /// <param name="entry">The list that was added.</param>
    /// <returns>The sentence.</returns>
    public static string Imported(WorkspaceEntry entry)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"« {entry.List.Name} » a été ajoutée à vos listes ({entry.FileName}).");

    /// <summary>
    /// Says how many lists a drop added.
    /// </summary>
    /// <param name="count">How many were added.</param>
    /// <returns>The sentence.</returns>
    public static string ImportedSeveral(int count)
        => string.Create(CultureInfo.CurrentCulture, $"{count} listes ont été ajoutées à vos listes.");

    /// <summary>
    /// Says a list was written somewhere.
    /// </summary>
    /// <param name="path">Where it went.</param>
    /// <returns>The sentence.</returns>
    public static string Exported(string path)
        => string.Create(CultureInfo.CurrentCulture, $"Liste enregistrée dans « {path} ».");

    /// <summary>
    /// Says a list was copied.
    /// </summary>
    /// <param name="entry">The copy.</param>
    /// <returns>The sentence.</returns>
    public static string Duplicated(WorkspaceEntry entry)
        => string.Create(CultureInfo.CurrentCulture, $"« {entry.List.Name} » a été créée.");

    /// <summary>
    /// Says a list was deleted.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <returns>The sentence.</returns>
    public static string Deleted(string name)
        => string.Create(CultureInfo.CurrentCulture, $"« {name} » a été supprimée.");

    /// <summary>
    /// Warns what deleting a list would take with it.
    /// </summary>
    /// <param name="name">The list's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The sentence.</returns>
    public static string ConfirmDeleteList(string name, int items)
        => items switch
        {
            0 => string.Create(CultureInfo.CurrentCulture, $"« {name} » est vide et son fichier sera supprimé."),
            1 => string.Create(CultureInfo.CurrentCulture, $"« {name} » contient 1 élément. Toute la liste sera supprimée."),
            _ => string.Create(CultureInfo.CurrentCulture, $"« {name} » contient {items} éléments. Toute la liste sera supprimée."),
        };

    /// <summary>
    /// Says an item was deleted, and how to get it back.
    /// </summary>
    /// <param name="text">Its label.</param>
    /// <returns>The sentence.</returns>
    public static string ItemDeleted(string text)
        => string.Create(CultureInfo.CurrentCulture, $"« {text} » supprimé. Ctrl+Z pour annuler.");

    /// <summary>
    /// Says a category was deleted, and how to get it back.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <returns>The sentence.</returns>
    public static string CategoryDeleted(string name)
        => string.Create(CultureInfo.CurrentCulture, $"Catégorie « {name} » supprimée. Ctrl+Z pour annuler.");

    /// <summary>
    /// Says something deleted was put back.
    /// </summary>
    /// <param name="label">What came back.</param>
    /// <returns>The sentence.</returns>
    public static string Restored(string label)
        => string.Create(CultureInfo.CurrentCulture, $"« {label} » a été rétabli.");

    /// <summary>
    /// Warns what deleting a category would take with it.
    /// </summary>
    /// <param name="name">The category's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The sentence.</returns>
    public static string ConfirmDeleteCategory(string name, int items)
        => items == 1
            ? string.Create(CultureInfo.CurrentCulture, $"« {name} » contient 1 élément. Il sera supprimé avec la catégorie.")
            : string.Create(CultureInfo.CurrentCulture, $"« {name} » contient {items} éléments. Ils seront supprimés avec la catégorie.");

    /// <summary>
    /// The "12 / 94" a progress indicator shows.
    /// </summary>
    /// <param name="done">How many are ticked.</param>
    /// <param name="total">How many there are.</param>
    /// <returns>The text.</returns>
    public static string Progress(int done, int total)
        => string.Create(CultureInfo.CurrentCulture, $"{done} / {total}");

    /// <summary>
    /// Says how a list is made up.
    /// </summary>
    /// <param name="categories">How many categories it has.</param>
    /// <param name="items">How many items it has.</param>
    /// <returns>The sentence.</returns>
    public static string Composition(int categories, int items)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"{categories} catégorie{(categories > 1 ? "s" : string.Empty)} · {items} élément{(items > 1 ? "s" : string.Empty)}");
}
