using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// Reads the stored lists: the part of <see cref="IWorkspaceStore"/> for who only shows them.
/// </summary>
public interface IListReader
{
    /// <summary>
    /// Reads every list.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The lists, ordered by name.</returns>
    Task<IReadOnlyList<WorkspaceEntry>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads what is on this device of lists that are kept elsewhere, without asking anybody.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// The lists as they were known last, ordered by name, or <see langword="null"/> when they are not kept elsewhere, or
    /// were never read.
    /// </returns>
    Task<IReadOnlyList<WorkspaceEntry>?> LoadKeptAsync(CancellationToken cancellationToken = default);
}
