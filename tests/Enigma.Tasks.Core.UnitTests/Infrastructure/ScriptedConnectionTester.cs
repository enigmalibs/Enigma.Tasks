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

    /// <summary>
    /// Gets or sets what a test waits for before it answers.
    /// </summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    /// <inheritdoc />
    public async Task<RemoteConnectionResult> TestAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        Tried.Add(connectionString);

        await Gate.WaitAsync(cancellationToken);

        return Result;
    }
}
