using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// Stores a list that changed: the part of <see cref="IWorkspaceStore"/> for who only saves.
/// </summary>
public interface IListWriter
{
    /// <summary>
    /// Stores what an entry's list holds now. A list deleted from here in the meantime stays deleted.
    /// </summary>
    /// <param name="entry">The entry to write.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the list is stored.</returns>
    /// <exception cref="ListChangedElsewhereException">
    /// Somebody else changed or removed the list since it was read. Nothing was written, and nothing will be
    /// until the lists are read again.
    /// </exception>
    Task SaveAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);
}
