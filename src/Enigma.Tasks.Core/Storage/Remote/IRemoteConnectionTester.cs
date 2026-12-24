using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// Tries a connection string out.
/// </summary>
public interface IRemoteConnectionTester
{
    /// <summary>
    /// Connects, and disconnects again.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>How it went; its message never holds the connection string.</returns>
    Task<RemoteConnectionResult> TestAsync(string connectionString, CancellationToken cancellationToken = default);
}
