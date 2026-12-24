using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The default <see cref="ICatalogStore"/>: the lists' <see cref="WorkspaceStore"/> over the other kind,
/// unticking every list that comes in.
/// </summary>
public sealed class CatalogStore : WorkspaceStore, ICatalogStore
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="repository">Where the catalogs are kept.</param>
    /// <param name="operations">Creates and copies lists.</param>
    /// <param name="reader">Reads an imported file in whichever format it is in.</param>
    public CatalogStore(IListRepository repository, ListOperations operations, ListTextReader reader)
        : base(repository, operations, reader)
    {
    }

    /// <inheritdoc />
    protected override ListKind Kind => ListKind.Catalog;

    /// <inheritdoc />
    protected override void Admit(TaskList list) => ListOperations.SetAllDone(list, done: false);
}
