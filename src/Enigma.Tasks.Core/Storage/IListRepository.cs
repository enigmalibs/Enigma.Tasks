using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// Where lists and catalogs are kept.
/// </summary>
/// <remarks>
/// <para>
/// Persistence and nothing else: no default names, no copies, no file formats. Those belong to the
/// workspace store above it, so that another engine only has to answer these four questions.
/// </para>
/// <para>
/// Every method throws <see cref="ListStorageException"/> when the engine fails, and either does all of
/// what it was asked or none of it.
/// </para>
/// </remarks>
public interface IListRepository
{
    /// <summary>
    /// Reads every list of one kind.
    /// </summary>
    /// <param name="kind">Which kind.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The lists, in no particular order; their categories and items in theirs.</returns>
    Task<IReadOnlyList<StoredList>> GetAllAsync(ListKind kind, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a list.
    /// </summary>
    /// <param name="id">Its identity; must not be taken.</param>
    /// <param name="kind">Which kind it is.</param>
    /// <param name="list">What is in it.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the list is stored.</returns>
    Task InsertAsync(string id, ListKind kind, TaskList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces what a list holds.
    /// </summary>
    /// <param name="id">Which list.</param>
    /// <param name="list">
    /// What is in it now. It is copied before the method returns, so the caller may go on changing it.
    /// </param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>
    /// <see langword="false"/> when there is no such list, in which case nothing is written: a save that
    /// was still waiting when its list was deleted must not bring the list back.
    /// </returns>
    Task<bool> UpdateAsync(string id, TaskList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a list and everything in it.
    /// </summary>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels the removal.</param>
    /// <returns><see langword="true"/> when there was one to remove.</returns>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
