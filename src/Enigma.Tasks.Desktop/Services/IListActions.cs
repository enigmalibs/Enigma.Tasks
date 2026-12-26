using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Everything that adds, copies, renames, removes or exports a list — with the notification that
/// says what happened.
/// </summary>
/// <remarks>
/// One place for these rather than a copy in every ViewModel: the library page, the window's
/// file drop and the keyboard shortcuts all do the same things, and they all have to keep
/// <see cref="IActiveListService"/> and the database in step.
/// </remarks>
public interface IListActions
{
    /// <summary>
    /// Creates an empty list and opens it.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new list, or <see langword="null"/> when it could not be created.</returns>
    Task<WorkspaceEntry?> CreateAsync(string? name = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores a list built elsewhere.
    /// </summary>
    /// <param name="list">The list.</param>
    /// <param name="open">Whether it becomes the open one.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The stored list, or <see langword="null"/> when it could not be written.</returns>
    Task<WorkspaceEntry?> AddAsync(TaskList list, bool open = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks for a file and adds it to the lists.
    /// </summary>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The imported list, or <see langword="null"/> when cancelled or unreadable.</returns>
    Task<WorkspaceEntry?> ImportFromFileAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a list pasted as text to the lists.
    /// </summary>
    /// <param name="text">The list, in either format.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The imported list, or <see langword="null"/> when the text is not a list.</returns>
    Task<WorkspaceEntry?> ImportTextAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds files dropped on the window to the lists.
    /// </summary>
    /// <param name="paths">The dropped files.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>How many were added.</returns>
    Task<int> ImportPathsAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default);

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
    /// Writes what is pending and reads everything again from the database.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns><see langword="false"/> when it could not be read; what is on screen is then left alone.</returns>
    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);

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
