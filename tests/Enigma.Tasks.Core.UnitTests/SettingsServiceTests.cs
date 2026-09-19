using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What the application remembers between runs, and what it does when it cannot read it.
/// </summary>
public sealed class SettingsServiceTests
{
    [Fact]
    public async Task LoadAsync_WithNoFile_LeavesTheDefaultsInPlace()
    {
        using TempWorkspace workspace = new();

        string? warning = await workspace.Settings.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Null(warning);
        Assert.Equal(ThemePreference.Dark, workspace.Settings.Current.Theme);
        Assert.Equal(workspace.Root, workspace.Settings.Current.WorkspacePath);
        Assert.Null(workspace.Settings.Current.LastListFile);
        Assert.False(workspace.Settings.Current.EditMode);
    }

    [Fact]
    public async Task UpdateAsync_WritesTheFileAndAnnouncesTheChange()
    {
        using TempWorkspace workspace = new();
        AppSettings? announced = null;
        workspace.Settings.Changed += (_, e) => announced = e.Settings;

        await workspace.Settings.UpdateAsync(
            settings => settings with { Theme = ThemePreference.Light, LastListFile = "liste-judith.json" },
            TestContext.Current.CancellationToken);

        Assert.True(File.Exists(workspace.Settings.SettingsPath));
        Assert.Equal(ThemePreference.Light, announced?.Theme);
        Assert.Contains(
            "\"theme\": \"Light\"",
            await File.ReadAllTextAsync(workspace.Settings.SettingsPath, TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateAsync_ThenLoadAsync_RoundTripsEverything()
    {
        using TempWorkspace workspace = new();

        await workspace.Settings.UpdateAsync(
            settings => (settings with
            {
                Theme = ThemePreference.System,
                LastListFile = "liste-judith.json",
                EditMode = true,
            }).WithCollapsed("liste-judith.json", ["c-1", "c-2"]),
            TestContext.Current.CancellationToken);

        SettingsService reopened = new(new SettingsLocation(workspace.Settings.SettingsPath, workspace.Root));
        Assert.Null(await reopened.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(ThemePreference.System, reopened.Current.Theme);
        Assert.Equal("liste-judith.json", reopened.Current.LastListFile);
        Assert.True(reopened.Current.EditMode);
        Assert.Equal(["c-1", "c-2"], reopened.Current.CollapsedIn("liste-judith.json"));
        Assert.Empty(reopened.Current.CollapsedIn("autre.json"));
    }

    [Fact]
    public async Task UpdateAsync_ThatChangesNothing_DoesNotWriteAndDoesNotAnnounce()
    {
        using TempWorkspace workspace = new();
        bool announced = false;
        workspace.Settings.Changed += (_, _) => announced = true;

        await workspace.Settings.UpdateAsync(settings => settings, TestContext.Current.CancellationToken);

        Assert.False(File.Exists(workspace.Settings.SettingsPath));
        Assert.False(announced);
    }

    [Fact]
    public async Task LoadAsync_WithAnUnreadableFile_FallsBackAndSaysSoWithoutDeletingIt()
    {
        using TempWorkspace workspace = new();
        Directory.CreateDirectory(Path.GetDirectoryName(workspace.Settings.SettingsPath)!);
        const string Broken = "{ \"theme\": ";
        await File.WriteAllTextAsync(workspace.Settings.SettingsPath, Broken, TestContext.Current.CancellationToken);

        string? warning = await workspace.Settings.LoadAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(warning);
        Assert.StartsWith("Les préférences enregistrées n’ont pas pu être relues", warning, StringComparison.Ordinal);
        Assert.Equal(ThemePreference.Dark, workspace.Settings.Current.Theme);
        Assert.Equal(
            Broken,
            await File.ReadAllTextAsync(workspace.Settings.SettingsPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoadAsync_WithNoWorkspaceInTheFile_UsesTheDefaultFolder()
    {
        using TempWorkspace workspace = new();
        Directory.CreateDirectory(Path.GetDirectoryName(workspace.Settings.SettingsPath)!);
        await File.WriteAllTextAsync(
            workspace.Settings.SettingsPath,
            """{ "theme": "Light" }""",
            TestContext.Current.CancellationToken);

        Assert.Null(await workspace.Settings.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(ThemePreference.Light, workspace.Settings.Current.Theme);
        Assert.Equal(workspace.Root, workspace.Settings.Current.WorkspacePath);
    }

    [Fact]
    public void WithCollapsed_RemovesTheEntryWhenNothingIsFolded()
    {
        AppSettings settings = new AppSettings().WithCollapsed("a.json", ["c-1"]);

        Assert.Single(settings.CollapsedCategories);
        Assert.Empty(settings.WithCollapsed("a.json", []).CollapsedCategories);
    }
}
