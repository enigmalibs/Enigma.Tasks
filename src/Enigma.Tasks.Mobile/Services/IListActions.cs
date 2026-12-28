using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Everything that adds, copies, renames or removes a list — with the message that says what
/// happened, or why it did not.
/// </summary>
/// <remarks>
/// One place for these rather than a copy in every ViewModel: each of them has to keep the files on
/// the phone and <see cref="IActiveListService"/> in step. None of them asks anything — asking is
/// the caller's job — and none of them throws for a failure the user can be told about.
/// </remarks>
public interface IListActions
{
    /// <summary>
    /// Creates an empty list.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new list, or <see langword="null"/> when it could not be created.</returns>
    Task<WorkspaceEntry?> CreateAsync(string? name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a list built in memory into a file of its own, and tracks it.
    /// </summary>
    /// <param name="list">The list to add.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new entry, or <see langword="null"/> when it could not be written.</returns>
    Task<WorkspaceEntry?> AddAsync(TaskList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a list, with fresh identifiers, into a file of its own.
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
    /// Asks where to save a list, and writes it there in the JSON file format — byte for byte what
    /// Enigma.Tasks writes, so the file imports on the desktop and on another phone.
    /// </summary>
    /// <param name="entry">The list to export.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    /// <returns><see langword="true"/> when the file was written.</returns>
    Task<bool> ExportAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks for one or more files and adds every readable list among them, reporting the ones that
    /// are not.
    /// </summary>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The lists added; empty when the user cancelled or nothing could be read.</returns>
    Task<IReadOnlyList<WorkspaceEntry>> ImportAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes what is pending and reads everything again from the database.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// <see langword="false"/> when it could not be read, which was said; what is on screen is then left alone.
    /// </returns>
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
    /// Stops sharing a list with everybody. The caller confirms first; this does not ask.
    /// </summary>
    /// <param name="entry">The list to keep to oneself.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when nobody else has the list any more.</returns>
    Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);
}
