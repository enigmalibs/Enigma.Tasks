using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage.Remote;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// Answers a connection test without a server.
/// </summary>
public sealed class ScriptedConnectionTester : IRemoteConnectionTester
{
    /// <summary>
    /// Gets or sets the answer.
    /// </summary>
    public RemoteConnectionResult Result { get; set; } = new(RemoteConnectionFailure.None, "Connected.");

    /// <summary>
    /// Gets the connection strings tried so far.
    /// </summary>
    public List<string> Tried { get; } = [];

    /// <inheritdoc />
    public Task<RemoteConnectionResult> TestAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        Tried.Add(connectionString);

        return Task.FromResult(Result);
    }
}
