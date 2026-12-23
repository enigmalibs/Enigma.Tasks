using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The lists the application works on.
/// </summary>
/// <remarks>
/// They are kept in a database, behind <see cref="IListRepository"/>; what goes in and out as a
/// file is in the exact format the Listes web app reads and writes.
/// </remarks>
public interface IWorkspaceStore
{
    /// <summary>
    /// Reads every list.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The lists, ordered by name.</returns>
    Task<IReadOnlyList<WorkspaceEntry>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an empty list and stores it.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> CreateAsync(string? name = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a list built elsewhere.
    /// </summary>
    /// <param name="list">The list; the new entry holds it, not a copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> AddAsync(TaskList list, CancellationToken cancellationToken = default);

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

    /// <summary>
    /// Reads a list from anywhere on disk and adds a copy of it to the workspace.
    /// </summary>
    /// <param name="sourcePath">The file to import, in either format.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The new entry.</returns>
    /// <remarks>The source file is read and never touched again.</remarks>
    Task<WorkspaceEntry> ImportAsync(string sourcePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a list from a stream and adds it to the workspace.
    /// </summary>
    /// <param name="source">The file's content, in either format. The caller closes it.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> ImportAsync(Stream source, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a list pasted as text to the workspace.
    /// </summary>
    /// <param name="text">The list, in either format.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> ImportTextAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a list to a file outside the workspace.
    /// </summary>
    /// <param name="list">The list to export.</param>
    /// <param name="destinationPath">Where to write it.</param>
    /// <param name="format">Which format to write.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The path actually written.</returns>
    Task<string> ExportAsync(
        TaskList list,
        string destinationPath,
        ListFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a list to a stream.
    /// </summary>
    /// <param name="list">The list to export.</param>
    /// <param name="destination">Where to write it. The caller closes it.</param>
    /// <param name="format">Which format to write.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once everything is written.</returns>
    Task ExportAsync(
        TaskList list,
        Stream destination,
        ListFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a list, identifiers included but renewed, into a new one.
    /// </summary>
    /// <param name="entry">The entry to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames a list.
    /// </summary>
    /// <param name="entry">The entry to rename.</param>
    /// <param name="name">The new name; a blank one is refused.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when the name actually changed.</returns>
    Task<bool> RenameAsync(WorkspaceEntry entry, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a list, or leaves it when it is somebody else's.
    /// </summary>
    /// <param name="entry">The entry to delete.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    /// <returns><see langword="true"/> when there was one to delete.</returns>
    Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Shares a list with another person, and notes on the entry who has it now.
    /// </summary>
    /// <param name="entry">The entry to share.</param>
    /// <param name="userName">The other person's name.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>What became of it.</returns>
    Task<ShareResult> ShareAsync(WorkspaceEntry entry, string userName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops sharing a list with everybody, and notes it on the entry.
    /// </summary>
    /// <param name="entry">The entry to keep to oneself.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when the list is the caller's own.</returns>
    Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);
}
