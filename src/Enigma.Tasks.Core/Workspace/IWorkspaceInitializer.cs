using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// Gets the database ready when the application starts, bringing in what an earlier version left.
/// </summary>
public interface IWorkspaceInitializer
{
    /// <summary>
    /// Imports an earlier version's files, if there are any left to import, and points the settings that
    /// named those files at the lists they became.
    /// </summary>
    /// <param name="cancellationToken">Cancels the work; it resumes where it stopped next time.</param>
    /// <returns>
    /// What could not be imported, and the earlier version's database when it was set aside, for the shell to
    /// report.
    /// </returns>
    /// <remarks>Runs after the settings are loaded and before the first list is.</remarks>
    Task<IReadOnlyList<WorkspaceProblem>> InitializeAsync(CancellationToken cancellationToken = default);
}
