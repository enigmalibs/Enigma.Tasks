using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Mobile.Services;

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
    /// <param name="notifications">Announces a deletion and offers to undo it.</param>
    /// <param name="catalogOperations">The rules for adding another catalog's items.</param>
    public CatalogEditor(
        IActiveCatalogService catalogs,
        ListOperations operations,
        INotificationService notifications,
        CatalogOperations catalogOperations)
        : base(catalogs, operations, notifications, catalogOperations)
    {
    }
}
