using Enigma.Tasks.Core.Operations;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Default <see cref="ICatalogEditor"/>: the lists' editor bound to the open catalog.
/// </summary>
public sealed class CatalogEditor : ListEditor, ICatalogEditor
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">Which catalog is open, and where a change becomes a scheduled save.</param>
    /// <param name="operations">The model's rules for every change.</param>
    /// <param name="catalogOperations">The rules for adding another catalog's items.</param>
    /// <param name="messages">Says what an edit did.</param>
    public CatalogEditor(
        IActiveCatalogService catalogs,
        ListOperations operations,
        CatalogOperations catalogOperations,
        IEditorMessages messages)
        : base(catalogs, operations, catalogOperations, messages)
    {
    }
}
