using System;
using System.Collections.Generic;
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
        Assert.Null(workspace.Settings.Current.WorkspacePath);
        Assert.Null(workspace.Settings.Current.LastListId);
        Assert.False(workspace.Settings.Current.EditMode);
    }

    [Fact]
    public async Task UpdateAsync_WritesTheFileAndAnnouncesTheChange()
    {
        using TempWorkspace workspace = new();
        AppSettings? announced = null;
        workspace.Settings.Changed += (_, e) => announced = e.Settings;

        await workspace.Settings.UpdateAsync(
            settings => settings with { Theme = ThemePreference.Light, LastListId = "list-1" },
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
                LastListId = "list-1",
                EditMode = true,
            }).WithCollapsed("list-1", ["c-1", "c-2"]).WithListOrder(["list-2", "list-1"]),
            TestContext.Current.CancellationToken);

        SettingsService reopened = new(workspace.Location);
        Assert.Null(await reopened.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(ThemePreference.System, reopened.Current.Theme);
        Assert.Equal("list-1", reopened.Current.LastListId);
        Assert.True(reopened.Current.EditMode);
        Assert.Equal(["c-1", "c-2"], reopened.Current.CollapsedIn("list-1"));
        Assert.Empty(reopened.Current.CollapsedIn("list-2"));
        Assert.Equal(["list-2", "list-1"], reopened.Current.ListOrder);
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

        Assert.Equal(
            "The saved preferences could not be read back (There is a mistake on line 1.); the default values are used.",
            warning);
        Assert.Equal(ThemePreference.Dark, workspace.Settings.Current.Theme);
        Assert.Equal(
            Broken,
            await File.ReadAllTextAsync(workspace.Settings.SettingsPath, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// What was chosen applies until the application is closed, and everything that shows it is told.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_WhenTheFileCannotBeWritten_ChangesTheSettingsAndSaysSo()
    {
        using TempWorkspace workspace = new();
        Directory.CreateDirectory(workspace.Settings.SettingsPath);
        List<ThemePreference> announced = [];
        workspace.Settings.Changed += (_, e) => announced.Add(e.Settings.Theme);

        SettingsNotSavedException failure = await Assert.ThrowsAsync<SettingsNotSavedException>(
            () => workspace.Settings.UpdateAsync(
                settings => settings with { Theme = ThemePreference.Light },
                TestContext.Current.CancellationToken));

        Assert.StartsWith("The preferences could not be saved (", failure.Message, StringComparison.Ordinal);
        Assert.EndsWith("What you chose applies until the application is closed.", failure.Message, StringComparison.Ordinal);
        Assert.Equal(ThemePreference.Light, workspace.Settings.Current.Theme);
        Assert.Equal([ThemePreference.Light], announced);

        // Back to the first choice, once there is somewhere to write it.
        Directory.Delete(workspace.Settings.SettingsPath);
        await workspace.Settings.UpdateAsync(
            settings => settings with { Theme = ThemePreference.Dark },
            TestContext.Current.CancellationToken);
        Assert.Equal([ThemePreference.Light, ThemePreference.Dark], announced);
        Assert.True(File.Exists(workspace.Settings.SettingsPath));
    }

    [Fact]
    public async Task LoadAsync_ReadsAFileOfVersion1()
    {
        using TempWorkspace workspace = new();
        Directory.CreateDirectory(Path.GetDirectoryName(workspace.Settings.SettingsPath)!);
        await File.WriteAllTextAsync(
            workspace.Settings.SettingsPath,
            """{ "theme": "Light", "workspacePath": "/lists", "lastListFile": "trip.json" }""",
            TestContext.Current.CancellationToken);

        Assert.Null(await workspace.Settings.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(ThemePreference.Light, workspace.Settings.Current.Theme);
        Assert.Equal("/lists", workspace.Settings.Current.WorkspacePath);
        Assert.Equal("trip.json", workspace.Settings.Current.LastListFile);
    }

    [Fact]
    public async Task WhatTheFileDoesNotSay_IsThisApplicationsDefault()
    {
        using TempWorkspace workspace = new();
        await File.WriteAllTextAsync(
            workspace.Settings.SettingsPath,
            """{ "editMode": true, "collapsedCategories": null }""",
            TestContext.Current.CancellationToken);
        SettingsService desktop = new(workspace.Location);
        SettingsService phone = new(workspace.Location, new AppSettings { Theme = ThemePreference.System });

        Assert.Equal(ThemePreference.System, phone.Current.Theme);
        await desktop.LoadAsync(TestContext.Current.CancellationToken);
        await phone.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ThemePreference.Dark, desktop.Current.Theme);
        Assert.Equal(ThemePreference.System, phone.Current.Theme);
        Assert.True(phone.Current.EditMode);
        Assert.Empty(phone.Current.CollapsedIn("list-1"));
    }

    [Fact]
    public async Task RemoteDatabase_SurvivesARestartAndHoldsNoPassword()
    {
        using TempWorkspace workspace = new();
        RemoteDatabaseSettings remote = new()
        {
            ProfileName = "Anna",
            Host = "h",
            Port = 6543,
            Database = "d",
            Username = "u",
            Parameters = "Timeout=5",
            PasswordSaved = true,
        };

        await workspace.Settings.UpdateAsync(
            settings => settings with { Database = DatabaseKind.Remote, RemoteDatabase = remote },
            TestContext.Current.CancellationToken);

        SettingsService reopened = new(workspace.Location);
        Assert.Null(await reopened.LoadAsync(TestContext.Current.CancellationToken));
        Assert.Equal(remote, reopened.Current.RemoteDatabase);
        Assert.Equal(DatabaseKind.Remote, reopened.Current.Database);

        string file = await File.ReadAllTextAsync(workspace.Settings.SettingsPath, TestContext.Current.CancellationToken);
        Assert.Contains("\"passwordSaved\"", file, StringComparison.Ordinal);
        Assert.Contains("\"database\": \"Remote\"", file, StringComparison.Ordinal);
        Assert.Contains("\"profileName\": \"Anna\"", file, StringComparison.Ordinal);
        Assert.DoesNotContain("\"password\":", file, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RemoteDatabase_IsNullInAFileThatDoesNotMentionIt()
    {
        using TempWorkspace workspace = new();
        await File.WriteAllTextAsync(
            workspace.Settings.SettingsPath,
            """{ "theme": "Light" }""",
            TestContext.Current.CancellationToken);

        Assert.Null(await workspace.Settings.LoadAsync(TestContext.Current.CancellationToken));
        Assert.Null(workspace.Settings.Current.RemoteDatabase);
        Assert.Equal(DatabaseKind.Local, workspace.Settings.Current.Database);
    }

    [Fact]
    public void WithCollapsed_RemovesTheEntryWhenNothingIsFolded()
    {
        AppSettings settings = new AppSettings().WithCollapsed("list-1", ["c-1"]);

        Assert.Single(settings.CollapsedCategories);
        Assert.Empty(settings.WithCollapsed("list-1", []).CollapsedCategories);
    }

    [Fact]
    public void WithListOrder_KeepsThePlacesOfWhatItDoesNotName()
    {
        AppSettings settings = new AppSettings().WithListOrder(["here-1", "here-2"]).WithListOrder(["there-2", "there-1"]);

        Assert.Equal(["there-2", "there-1", "here-1", "here-2"], settings.ListOrder);
        Assert.Equal(["here-2", "here-1", "there-2", "there-1"], settings.WithListOrder(["here-2", "here-1"]).ListOrder);
    }
}
