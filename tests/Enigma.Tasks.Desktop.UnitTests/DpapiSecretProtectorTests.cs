using System;
using Enigma.Tasks.Desktop.Services.Secrets;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// Windows' own encryption, which only Windows can test.
/// </summary>
public sealed class DpapiSecretProtectorTests
{
    [Fact]
    public void ASecret_IsOpenedAgainAndADamagedOneIsNot()
    {
        if (OperatingSystem.IsWindows())
        {
            DpapiSecretProtector protector = new();
            byte[] secret = "pässwörd"u8.ToArray();

            byte[] blob = protector.Protect(secret);

            Assert.NotEqual(secret, blob);
            Assert.Equal(secret, protector.Unprotect(blob));
            Assert.Null(protector.Unprotect([1, 2, 3]));
        }
        else
        {
            Assert.Skip("Windows only.");
        }
    }
}
