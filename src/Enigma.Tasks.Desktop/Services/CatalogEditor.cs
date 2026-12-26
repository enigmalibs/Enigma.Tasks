using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="ICatalogEditor"/>: the lists' editor over the open catalog.
/// </summary>
public sealed class CatalogEditor : ListEditor, ICatalogEditor
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">The catalog being edited.</param>
    /// <param name="operations">The model rules.</param>
    /// <param name="catalogOperations">The rules for adding items from a catalog.</param>
    /// <param name="infoBar">Where a deletion is announced.</param>
    public CatalogEditor(
        IActiveCatalogService catalogs,
        ListOperations operations,
        CatalogOperations catalogOperations,
        IInfoBarService infoBar)
        : base(catalogs, operations, catalogOperations, infoBar)
    {
    }
}
