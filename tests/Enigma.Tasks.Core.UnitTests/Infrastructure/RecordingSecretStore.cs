using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// Keeps secrets in memory, and fails when told to.
/// </summary>
public sealed class RecordingSecretStore : ISecretStore
{
    /// <inheritdoc />
    public bool IsPersistent { get; set; } = true;

    /// <summary>
    /// Gets or sets what every call throws, if anything.
    /// </summary>
    public SecretStoreException? Failure { get; set; }

    /// <summary>
    /// Gets what is kept.
    /// </summary>
    public Dictionary<string, string> Secrets { get; } = [];

    /// <inheritdoc />
    public Task<string?> ReadAsync(string name, CancellationToken cancellationToken = default)
        => Failure is null ? Task.FromResult(Secrets.GetValueOrDefault(name)) : Task.FromException<string?>(Failure);

    /// <inheritdoc />
    public Task WriteAsync(string name, string secret, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        Secrets[name] = secret;

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        Secrets.Remove(name);

        return Task.CompletedTask;
    }
}
