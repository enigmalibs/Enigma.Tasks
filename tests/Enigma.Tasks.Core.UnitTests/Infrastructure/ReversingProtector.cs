using System.Linq;
using Enigma.Tasks.Core.Security;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// "Encrypts" by reversing the bytes: enough to see that a store asks for it.
/// </summary>
public sealed class ReversingProtector : ISecretProtector
{
    /// <summary>
    /// Gets or sets a value indicating whether blobs can no longer be opened.
    /// </summary>
    public bool HasLostItsKey { get; set; }

    /// <inheritdoc />
    public byte[] Protect(byte[] secret) => [.. secret.AsEnumerable().Reverse()];

    /// <inheritdoc />
    public byte[]? Unprotect(byte[] blob) => HasLostItsKey ? null : [.. blob.AsEnumerable().Reverse()];
}
