using System;
using System.IO;
using System.Linq;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What <c>buildmsi.ps1</c> writes into every MSI, and nothing in the build would notice changing: the code
/// that makes one MSI replace another, and the names the user sees.
/// </summary>
public sealed class WindowsInstallerIdentityTests
{
    /// <summary>
    /// The product line's upgrade code. An MSI with a different one installs a new version beside the old
    /// instead of replacing it, so this literal must never change.
    /// </summary>
    private const string UpgradeCode = "0d438bd4-a95a-4227-b0fa-4b499fe2adc0";

    [Fact]
    public void EveryMsi_CarriesTheProductLinesUpgradeCode()
    {
        string[] script = File.ReadAllLines(Script("buildmsi.ps1"));

        Assert.Contains($"$UpgradeCode = '{UpgradeCode}'", script);
        Assert.Contains("    upgradeCode   = $UpgradeCode", script);
    }

    [Fact]
    public void TheShortcuts_AreNamedLikeTheApplicationAndItsLinuxLauncherEntry()
    {
        string[] entry = File.ReadAllLines(Path.Combine(RepositoryRoot.Path, "packaging", "linux", "enigma-tasks.desktop.in"));
        string[] script = File.ReadAllLines(Script("buildmsi.ps1"));

        Assert.Contains($"$ProductName = '{Strings.AppName}'", script);
        Assert.Equal(2, script.Count(line => line.Trim() == "shortcutName = $ProductName"));
        Assert.Contains($"Name={Strings.AppName}", entry);
    }

    [Fact]
    public void TheClean_KeepsTheAndroidSigningKeys()
        => Assert.Contains("& git -C $root clean -dxf -e '*.keystore' -e '*.jks'", File.ReadAllLines(Script("buildmsi.ps1")));

    [Theory]
    [InlineData("buildmsi.ps1")]
    [InlineData("publish.ps1")]
    public void ThePowerShellScripts_AreAscii(string script)
    {
        // Windows PowerShell 5.1 reads a script without a byte-order mark in the ANSI code page, so a
        // non-ASCII character in it would be misread rather than refused.
        Assert.DoesNotContain(File.ReadAllBytes(Script(script)), value => value > 0x7F);
    }

    [Fact]
    public void TheBatchTwin_RunsTheScriptBesideIt()
    {
        string text = File.ReadAllText(Script("buildmsi.bat"));

        Assert.Contains("-ExecutionPolicy Bypass -File \"%~dp0buildmsi.ps1\"", text, StringComparison.Ordinal);
        Assert.Contains("exit /b %ERRORLEVEL%", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWorkerTheScriptRuns_IsBesideIt()
    {
        string text = File.ReadAllText(Script("buildmsi.ps1"));

        Assert.Contains("'Enigma.Msi.Worker\\Enigma.Msi.Worker.exe'", text, StringComparison.Ordinal);
        Assert.True(File.Exists(Script(Path.Combine("Enigma.Msi.Worker", "Enigma.Msi.Worker.exe"))));
    }

    private static string Script(string name) => Path.Combine(RepositoryRoot.Path, "packaging", "windows", name);
}
