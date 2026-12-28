using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// The ways to a new list: the part of <see cref="IListActions"/> for who adds one.
/// </summary>
public interface INewListActions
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
}
