namespace Enigma.Tasks.Core.Security;

/// <summary>
/// Encrypts a secret with a key the operating system holds.
/// </summary>
/// <remarks>
/// The caller wipes every array that holds a secret in clear, the one it gives and the one it gets: each
/// method returns a new array, and keeps none.
/// </remarks>
public interface ISecretProtector
{
    /// <summary>
    /// Encrypts a secret.
    /// </summary>
    /// <param name="secret">The secret.</param>
    /// <returns>What <see cref="Unprotect"/> opens again, on this device only.</returns>
    /// <exception cref="System.Security.Cryptography.CryptographicException">The system refused.</exception>
    /// <exception cref="SecretStoreException">The system refused, and the message says so to the user.</exception>
    byte[] Protect(byte[] secret);

    /// <summary>
    /// Decrypts a secret.
    /// </summary>
    /// <param name="blob">What <see cref="Protect"/> returned.</param>
    /// <returns>
    /// The secret, or <see langword="null"/> when the blob can no longer be opened: damaged, or
    /// encrypted on another device or by another user.
    /// </returns>
    byte[]? Unprotect(byte[] blob);
}
