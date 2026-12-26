using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// What can be done to a list there is: the part of <see cref="IListActions"/> for a page about one list.
/// </summary>
public interface IEntryActions
{
    /// <summary>
    /// Copies a list.
    /// </summary>
    /// <param name="entry">The list to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The copy, or <see langword="null"/> when it could not be made.</returns>
    Task<WorkspaceEntry?> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames a list.
    /// </summary>
    /// <param name="entry">The list to rename.</param>
    /// <param name="name">The new name.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when the name actually changed.</returns>
    Task<bool> RenameAsync(WorkspaceEntry entry, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a list. The caller confirms first; this does not ask.
    /// </summary>
    /// <param name="entry">The list to delete.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    /// <returns><see langword="true"/> when it is gone.</returns>
    Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks where to write a list, and writes it there.
    /// </summary>
    /// <param name="entry">The list to export.</param>
    /// <param name="format">Which format to write.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    /// <returns>The path written, or <see langword="null"/> when cancelled or refused.</returns>
    Task<string?> ExportAsync(
        WorkspaceEntry entry,
        ListFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Shares a list with another person, and says what became of it.
    /// </summary>
    /// <param name="entry">The list to share.</param>
    /// <param name="userName">The other person's name.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when the other person has the list now, or already had it.</returns>
    Task<bool> ShareAsync(WorkspaceEntry entry, string userName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops sharing a list with everybody.
    /// </summary>
    /// <param name="entry">The list to keep to oneself.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when nobody else has the list any more.</returns>
    Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);
}
