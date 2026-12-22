using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Security;

/// <summary>
/// Keeps short secrets, such as a password, where the operating system protects them.
/// </summary>
/// <remarks>
/// A name is lower-case letters, digits and dashes, 64 at most. Every failure is a
/// <see cref="SecretStoreException"/>, whose message can be shown.
/// </remarks>
public interface ISecretStore
{
    /// <summary>
    /// Gets a value indicating whether a secret survives a restart of the application.
    /// </summary>
    bool IsPersistent { get; }

    /// <summary>
    /// Reads a secret.
    /// </summary>
    /// <param name="name">The secret's name.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The secret, or <see langword="null"/> when there is none.</returns>
    Task<string?> ReadAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Keeps a secret, replacing the one of that name.
    /// </summary>
    /// <param name="name">The secret's name.</param>
    /// <param name="secret">The secret.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the secret is kept.</returns>
    Task WriteAsync(string name, string secret, CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets a secret. One that does not exist is not an error.
    /// </summary>
    /// <param name="name">The secret's name.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    /// <returns>A task that completes once the secret is gone.</returns>
    Task DeleteAsync(string name, CancellationToken cancellationToken = default);
}
