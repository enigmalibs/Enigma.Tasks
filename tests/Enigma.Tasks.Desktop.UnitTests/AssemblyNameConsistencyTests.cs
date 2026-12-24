using System;
using System.IO;
using System.Xml.Linq;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The application's assembly name is written in places the compiler cannot reach: the Linux installer and
/// uninstaller, which look for the launcher it becomes, the publish scripts, which name its project, the
/// Windows installer, whose shortcuts start its executable, the launcher entry, which matches the window
/// class Avalonia takes from it, and the Windows manifest. Nothing but this test ties them to the assembly
/// the build really produces.
/// </summary>
public sealed class AssemblyNameConsistencyTests
{
    private static readonly string AssemblyName = typeof(App).Assembly.GetName().Name ?? string.Empty;

    [Theory]
    [InlineData("install.sh")]
    [InlineData("uninstall.sh")]
    public void TheInstallerAndTheUninstaller_LookForTheLauncherTheBuildProduces(string script)
        => Assert.Contains($"readonly APP_EXE='{AssemblyName}'", File.ReadAllLines(Packaging("linux", script)));

    [Theory]
    [InlineData("windows", "publish.ps1", "win-x64")]
    [InlineData("windows", "publish.bat", "win-x64")]
    [InlineData("linux", "publish.sh", "linux-x64")]
    public void ThePublishScripts_PublishTheProjectOfTheAssembly(string platform, string script, string runtime)
    {
        // Each script resolves the project from where it sits, with its own platform's separator.
        string text = File.ReadAllText(Packaging(platform, script)).Replace('\\', '/');

        Assert.Contains($"../../src/{AssemblyName}", text, StringComparison.Ordinal);
        Assert.Contains($"-c Release -r {runtime} -p:PublishReadyToRun=true", text, StringComparison.Ordinal);
        Assert.True(Directory.Exists(Path.Combine(RepositoryRoot.Path, "src", AssemblyName)));
    }

    [Fact]
    public void TheWindowsInstaller_PackagesAndStartsTheExecutableOfTheAssembly()
    {
        // The publish folder the MSI packages and the executable its shortcuts start both take this line.
        Assert.Contains($"$Assembly = '{AssemblyName}'", File.ReadAllLines(Packaging("windows", "buildmsi.ps1")));
    }

    [Fact]
    public void TheLauncherEntry_ExpectsTheWindowClassOfTheAssembly()
        => Assert.Contains($"StartupWMClass={AssemblyName}", File.ReadAllLines(Packaging("linux", "enigma-tasks.desktop.in")));

    [Fact]
    public void TheWindowsManifest_IsNamedAfterTheAssembly()
    {
        XNamespace assembly = "urn:schemas-microsoft-com:asm.v1";
        XDocument manifest = XDocument.Load(Path.Combine(RepositoryRoot.Path, "src", AssemblyName, "app.manifest"));

        Assert.Equal(AssemblyName, manifest.Root?.Element(assembly + "assemblyIdentity")?.Attribute("name")?.Value);
    }

    private static string Packaging(string platform, string file)
        => Path.Combine(RepositoryRoot.Path, "packaging", platform, file);
}
