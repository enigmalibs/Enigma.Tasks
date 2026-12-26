using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// A database that holds the tables of the lists: how to reach it, and for whom.
/// </summary>
/// <remarks>
/// The statements are the same for every engine and belong to <see cref="Sql.SqlListRepository"/>. What
/// differs — opening a connection, making sure of the tables, the engine's own failures — is here.
/// </remarks>
public interface IListDatabase
{
    /// <summary>
    /// Gets the name of the person the lists are read and written for.
    /// </summary>
    /// <exception cref="ListStorageException">None is chosen.</exception>
    string UserName { get; }

    /// <summary>
    /// Gets what the identity of <see cref="UserName"/> may be remembered for: equal as long as it is the same
    /// person in the same database, and <see langword="null"/> where it is not to be remembered.
    /// </summary>
    object? UserScope { get; }

    /// <summary>
    /// Runs work on an open connection.
    /// </summary>
    /// <typeparam name="T">What it produces.</typeparam>
    /// <param name="work">What to do; the connection is closed when it completes.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>What <paramref name="work"/> returned.</returns>
    /// <exception cref="ListStorageException">The engine failed, or the database is not usable.</exception>
    Task<T> UseAsync<T>(
        Func<DbConnection, CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default);
}
