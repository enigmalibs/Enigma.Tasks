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
}
