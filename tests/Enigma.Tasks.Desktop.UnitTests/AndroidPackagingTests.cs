using System;
using System.IO;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What the two scripts that build the signed <c>.apk</c>, for bash and for PowerShell, must both do, and
/// nothing in the build would notice: they are twins, so a change to one belongs in the other.
/// </summary>
public sealed class AndroidPackagingTests
{
    [Fact]
    public void TheClean_KeepsTheSigningKeysAndTheArtifacts()
    {
        // The earlier packages and the MSI are in artifacts/, and a lost signing key cannot be replaced.
        Assert.Contains("git -C \"$ROOT\" clean -dxf -e '*.keystore' -e '*.jks' -e '/artifacts/'", Lines("android-signed-apk.sh"));
        Assert.Contains("    & git -C $root clean -dxf -e '*.keystore' -e '*.jks' -e '/artifacts/'", Lines("android-signed-apk.ps1"));
    }

    [Fact]
    public void TheApk_IsNamedAfterItsVersionAndTheDebugKey_InArtifacts()
    {
        string[] shell = Lines("android-signed-apk.sh");
        string[] powerShell = Lines("android-signed-apk.ps1");

        Assert.Contains("readonly ARTIFACTS=\"$ROOT/artifacts\"", shell);
        Assert.Contains("apk=\"$ARTIFACTS/Enigma.Tasks-$version$suffix.apk\"", shell);
        Assert.Contains("[[ \"$debug_key\" != true ]] || suffix=\"-debug-key\"", shell);

        Assert.Contains("$artifacts = Join-Path $root 'artifacts'", powerShell);
        Assert.Contains("$apk = Join-Path $artifacts \"Enigma.Tasks-$version$suffix.apk\"", powerShell);
        Assert.Contains("$suffix = if ($DebugKey) { '-debug-key' } else { '' }", powerShell);
    }

    [Fact]
    public void ThePowerShellScript_IsAscii()
        // Windows PowerShell 5.1 reads a script without a byte-order mark in the ANSI code page.
        => Assert.DoesNotContain(File.ReadAllBytes(Script("android-signed-apk.ps1")), value => value > 0x7F);

    [Fact]
    public void TheBatchTwin_RunsTheScriptBesideIt_WithItsArguments()
    {
        string text = File.ReadAllText(Script("android-signed-apk.bat"));

        Assert.Contains("-ExecutionPolicy Bypass -File \"%~dp0android-signed-apk.ps1\" %*", text, StringComparison.Ordinal);
        Assert.Contains("exit /b %ERRORLEVEL%", text, StringComparison.Ordinal);
    }

    private static string[] Lines(string name) => File.ReadAllLines(Script(name));

    private static string Script(string name) => Path.Combine(RepositoryRoot.Path, "packaging", "android", name);
}
