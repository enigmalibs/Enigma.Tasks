using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Moves the whole application from one database to the other: what was typed is saved where it was typed,
/// and nothing read from one is ever saved to the other.
/// </summary>
public interface IDatabaseSwitcher
{
    /// <summary>
    /// Gets the database in use.
    /// </summary>
    DatabaseKind Current { get; }

    /// <summary>
    /// Writes every pending change of the lists and the catalogs to the database in use.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting for the writes, which go on.</param>
    /// <returns>A task that completes once everything is stored, or its failure reported.</returns>
    Task FlushAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets the lists and the catalogs, and reads them from the database in use: what is on this device first, when the
    /// database is not.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// <see langword="null"/>, or a sentence that says why they could not be read: there are none then, or those that were
    /// on this device.
    /// </returns>
    Task<string?> ReloadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Uses a database from now on. Does nothing when it is the one in use.
    /// </summary>
    /// <param name="kind">Which one.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns><see langword="null"/>, or a sentence that says what went wrong.</returns>
    Task<string?> UseAsync(DatabaseKind kind, CancellationToken cancellationToken = default);
}
