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
/// Persistence and nothing else: no default names, no copies, no file formats, no sentences. Those belong
/// to the workspace store above it.
/// </para>
/// <para>
/// Everything is done for one person, whom the repository knows: they read and save the lists that are
/// theirs and those shared with them, and only the owner of a list shares it or removes it for everybody.
/// Somebody else may be working on the same database, so a save says which version it was made from.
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
    /// Reads what is on this device of a kind that is kept elsewhere, without asking anybody.
    /// </summary>
    /// <param name="kind">Which kind.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// The lists, which may have changed since, or <see langword="null"/>, the default, when there is nothing of the sort
    /// here: <see cref="GetAllAsync"/> is what there is then.
    /// </returns>
    Task<IReadOnlyList<StoredList>?> GetKeptAsync(ListKind kind, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<StoredList>?>(null);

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
    /// Replaces what a list holds, if nobody else has since it was read.
    /// </summary>
    /// <param name="id">Which list.</param>
    /// <param name="list">
    /// What is in it now. It is copied before the method returns, so the caller may go on changing it.
    /// </param>
    /// <param name="version">The version the change was made to. A new list is at version 1.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>
    /// Whether it was saved, in which case the list is now at the next version. Otherwise nothing is
    /// written: another person's change is never overwritten, and a deleted list is not brought back.
    /// </returns>
    Task<UpdateResult> UpdateAsync(string id, TaskList list, int version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a list: for everybody when it is the caller's own, for the caller alone when it is shared
    /// with them.
    /// </summary>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels the removal.</param>
    /// <returns><see langword="true"/> when there was something to remove.</returns>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gives another person a list, to read and to change.
    /// </summary>
    /// <param name="id">Which list; the caller must own it.</param>
    /// <param name="userName">The other person's name, in any case. They must have used this database.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>What became of it.</returns>
    Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes a list back from everybody it is shared with.
    /// </summary>
    /// <param name="id">Which list.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>
    /// <see langword="true"/> when the caller owns the list, which nobody else has any more.
    /// </returns>
    Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default);
}
