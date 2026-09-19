using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The folder of list files the application works out of.
/// </summary>
/// <remarks>
/// Every list is one ordinary <c>.json</c> file in the exact format the Listes web app reads and
/// writes. There is no container, no index and no database: the workspace <em>is</em> the export,
/// which is what makes moving a list somewhere else a copy rather than a conversion.
/// </remarks>
public interface IWorkspaceStore
{
    /// <summary>
    /// Gets the folder the lists live in.
    /// </summary>
    string RootPath { get; }

    /// <summary>
    /// Reads every list in the folder.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The lists that could be read, and the files that could not.</returns>
    Task<WorkspaceLoadResult> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an empty list and writes it out.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> CreateAsync(string? name = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes an entry's list back to its file.
    /// </summary>
    /// <param name="entry">The entry to write.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the file is in place.</returns>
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
    /// Copies a list, identifiers included but renewed, into a file of its own.
    /// </summary>
    /// <param name="entry">The entry to copy.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The new entry.</returns>
    Task<WorkspaceEntry> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames a list, and its file with it.
    /// </summary>
    /// <param name="entry">The entry to rename.</param>
    /// <param name="name">The new name; a blank one is refused.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns><see langword="true"/> when the name actually changed.</returns>
    Task<bool> RenameAsync(WorkspaceEntry entry, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a list's file.
    /// </summary>
    /// <param name="entry">The entry to delete.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    /// <returns><see langword="true"/> when a file was actually deleted.</returns>
    Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default);
}
