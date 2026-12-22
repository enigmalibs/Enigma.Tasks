using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Everything that adds, copies, renames, removes or exports a list — with the notification that
/// says what happened.
/// </summary>
/// <remarks>
/// One place for these rather than a copy in every ViewModel: the library page, the window's
/// file drop and the keyboard shortcuts all do the same things, and they all have to keep
/// <see cref="IActiveListService"/> and the folder on disk in step.
/// </remarks>
public interface IListActions
{
    /// <summary>
    /// Gets the folder the lists live in.
    /// </summary>
    string WorkspacePath { get; }

    /// <summary>
    /// Creates an empty list and opens it.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new list, or <see langword="null"/> when it could not be created.</returns>
    Task<WorkspaceEntry?> CreateAsync(string? name = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks for a file and adds it to the workspace.
    /// </summary>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The imported list, or <see langword="null"/> when cancelled or unreadable.</returns>
    Task<WorkspaceEntry?> ImportFromFileAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a list pasted as text to the workspace.
    /// </summary>
    /// <param name="text">The list, in either format.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The imported list, or <see langword="null"/> when the text is not a list.</returns>
    Task<WorkspaceEntry?> ImportTextAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds files dropped on the window to the workspace.
    /// </summary>
    /// <param name="paths">The dropped files.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>How many were added.</returns>
    Task<int> ImportPathsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a list into a file of its own.
    /// </summary>
    /// <param name="entry">The list to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The copy, or <see langword="null"/> when it could not be made.</returns>
    Task<WorkspaceEntry?> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames a list, and its file with it.
    /// </summary>
    /// <param name="entry">The list to rename.</param>
    /// <param name="name">The new name.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when the name actually changed.</returns>
    Task<bool> RenameAsync(WorkspaceEntry entry, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a list's file. The caller confirms first; this does not ask.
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
    /// Re-reads the workspace folder.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>A task that completes once the lists have been re-read.</returns>
    Task RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows the workspace folder in the system's file manager.
    /// </summary>
    void RevealWorkspace();
}
