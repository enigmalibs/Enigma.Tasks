using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Security;

/// <summary>
/// The store of a system with no protected storage: it keeps nothing, rather than keep a secret in a
/// plain file.
/// </summary>
public sealed class NoSecretStore : ISecretStore
{
    /// <inheritdoc />
    public bool IsPersistent => false;

    /// <inheritdoc />
    public Task<string?> ReadAsync(string name, CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    /// <inheritdoc />
    public Task WriteAsync(string name, string secret, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    /// <inheritdoc />
    public Task DeleteAsync(string name, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
