using Enigma.Tasks.Mobile.Resources;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// The messages a <see cref="ListActions"/> reports with that name what its files are — lists or
/// catalogs. The messages that read the same for both are not here.
/// </summary>
/// <param name="CreateFailed">Creating failed; {0} is why.</param>
/// <param name="DuplicateFailed">Duplicating failed; {0} is why.</param>
/// <param name="RenameFailed">Renaming failed; {0} is why.</param>
/// <param name="DeleteFailed">Deleting failed; {0} is why.</param>
/// <param name="ExportFailed">Exporting failed; {0} is why.</param>
/// <param name="ImportedOne">One file came in; {0} is its name.</param>
/// <param name="ImportedMany">Several files came in; {0} is how many.</param>
public sealed record ListActionWording(
    string CreateFailed,
    string DuplicateFailed,
    string RenameFailed,
    string DeleteFailed,
    string ExportFailed,
    string ImportedOne,
    string ImportedMany)
{
    /// <summary>
    /// Gets the wording for lists.
    /// </summary>
    public static ListActionWording Lists { get; } = new(
        Strings.CreateFailed,
        Strings.DuplicateFailed,
        Strings.RenameFailed,
        Strings.DeleteFailed,
        Strings.ExportFailed,
        Strings.ImportedOne,
        Strings.ImportedMany);

    /// <summary>
    /// Gets the wording for catalogs.
    /// </summary>
    public static ListActionWording Catalogs { get; } = new(
        Strings.CatalogCreateFailed,
        Strings.CatalogDuplicateFailed,
        Strings.CatalogRenameFailed,
        Strings.CatalogDeleteFailed,
        Strings.CatalogExportFailed,
        Strings.CatalogImportedOne,
        Strings.CatalogImportedMany);
}
