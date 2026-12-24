using System.Runtime.Versioning;
using System.Security.Cryptography;
using Enigma.Tasks.Core.Security;

namespace Enigma.Tasks.Desktop.Services.Secrets;

/// <summary>
/// Encrypts with Windows' own key for the signed-in user (DPAPI).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiSecretProtector : ISecretProtector
{
    private static readonly byte[] Entropy = "Enigma.Tasks"u8.ToArray();

    /// <inheritdoc />
    public byte[] Protect(byte[] secret) => ProtectedData.Protect(secret, Entropy, DataProtectionScope.CurrentUser);

    /// <inheritdoc />
    public byte[]? Unprotect(byte[] blob)
    {
        try
        {
            return ProtectedData.Unprotect(blob, Entropy, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
