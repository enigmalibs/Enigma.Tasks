namespace Enigma.Tasks.Core.Model;

/// <summary>
/// The list file format this application reads and writes.
/// </summary>
/// <remarks>
/// These values are the compatibility contract with the Listes web app: the same schema
/// version, and the same default names it substitutes for a missing or blank one. Changing
/// any of them changes the file format, not just this application.
/// </remarks>
public static class ListSchema
{
    /// <summary>
    /// The schema version written into every file, and the highest one that can be read.
    /// </summary>
    public const int Version = 1;

    /// <summary>
    /// The name given to a list that has none.
    /// </summary>
    public const string DefaultListName = "Nouvelle liste";

    /// <summary>
    /// The name given to a category that has none.
    /// </summary>
    public const string DefaultCategoryName = "Nouvelle catégorie";

    /// <summary>
    /// The category items get when a Markdown file lists them before its first heading.
    /// </summary>
    public const string LooseCategoryName = "Sans catégorie";
}
