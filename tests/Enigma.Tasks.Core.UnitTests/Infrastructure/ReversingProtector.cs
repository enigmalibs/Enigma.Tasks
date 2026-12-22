using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Enigma.Tasks.Core.Security;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// "Encrypts" by reversing the bytes: enough to see that a store asks for it, and what becomes of the arrays
/// that held the secret in clear.
/// </summary>
public sealed class ReversingProtector : ISecretProtector
{
    /// <summary>
    /// Gets or sets a value indicating whether blobs can no longer be opened.
    /// </summary>
    public bool HasLostItsKey { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the system refuses to encrypt.
    /// </summary>
    public bool Refuses { get; set; }

    /// <summary>
    /// Gets the very arrays that held a secret in clear: those given to <see cref="Protect"/> and those
    /// returned by <see cref="Unprotect"/>.
    /// </summary>
    public List<byte[]> InClear { get; } = [];

    /// <inheritdoc />
    public byte[] Protect(byte[] secret)
    {
        InClear.Add(secret);

        return Refuses ? throw new CryptographicException("refused") : [.. secret.AsEnumerable().Reverse()];
    }

    /// <inheritdoc />
    public byte[]? Unprotect(byte[] blob)
    {
        if (HasLostItsKey)
        {
            return null;
        }

        byte[] secret = [.. blob.AsEnumerable().Reverse()];
        InClear.Add(secret);

        return secret;
    }
}
