using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The first start after an update from version 1: the same lists, the same one open, the same
/// categories folded.
/// </summary>
public sealed class WorkspaceInitializerTests : IDisposable
{
    private const string Trip = """{"name":"Trip","categories":[{"id":"c-1","name":"Bag","items":[]}]}""";

    private readonly TempWorkspace _workspace = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _workspace.Dispose();

    [Fact]
    public async Task ANewInstallation_StartsEmpty_AndSaysNothing()
    {
        Directory.Delete(_workspace.Root);

        (ISettingsService settings, IReadOnlyList<WorkspaceProblem> problems) = await StartAsync();

        Assert.Empty(problems);
        Assert.Empty(await ListsAsync());
        Assert.False(File.Exists(settings.SettingsPath));
    }

    [Fact]
    public async Task AVersion1Installation_KeepsItsLists_ItsOpenList_AndItsFoldedCategories()
    {
        _workspace.WriteRaw("trip.json", Trip);
        _workspace.WriteRaw("other.json", """{"name":"Other","categories":[]}""");
        WriteSettings($$"""
            {
              "theme": "Light",
              "workspacePath": {{System.Text.Json.JsonSerializer.Serialize(_workspace.Root)}},
              "lastListFile": "Trip.json",
              "collapsedCategories": { "trip.json": ["c-1"], "gone.json": ["c-9"] }
            }
            """);

        (ISettingsService settings, IReadOnlyList<WorkspaceProblem> problems) = await StartAsync();

        Assert.Empty(problems);
        IReadOnlyList<WorkspaceEntry> lists = await ListsAsync();
        Assert.Equal(["Other", "Trip"], lists.Select(entry => entry.List.Name));
        Assert.Equal(lists[1].Id, settings.Current.LastListId);
        Assert.Null(settings.Current.LastListFile);
        Assert.Equal(["c-1"], settings.Current.CollapsedIn(lists[1].Id));
        Assert.Empty(settings.Current.CollapsedIn("trip.json"));
        Assert.Equal(ThemePreference.Light, settings.Current.Theme);
    }

    [Fact]
    public async Task ALaterStart_LeavesTheListsAndTheSettingsAlone()
    {
        _workspace.WriteRaw("trip.json", Trip);
        WriteSettings("""{ "lastListFile": "trip.json" }""");
        (ISettingsService settings, _) = await StartAsync();

        WorkspaceEntry second = await _workspace.Store.CreateAsync("Second", Token);
        await settings.UpdateAsync(current => current with { LastListId = second.Id }, Token);

        (ISettingsService later, IReadOnlyList<WorkspaceProblem> problems) = await StartAsync();

        Assert.Empty(problems);
        Assert.Equal(second.Id, later.Current.LastListId);
        Assert.Equal(2, (await ListsAsync()).Count);
    }

    [Fact]
    public async Task ACrashBeforeTheSettingsFollowed_IsCaughtUpWith()
    {
        _workspace.WriteRaw("trip.json", Trip);
        await StartAsync();

        // As if the settings had never been written after the import.
        WriteSettings("""{ "lastListFile": "trip.json", "collapsedCategories": { "trip.json": ["c-1"] } }""");
        (ISettingsService settings, _) = await StartAsync();

        string id = Assert.Single(await ListsAsync()).Id;
        Assert.Equal(id, settings.Current.LastListId);
        Assert.Equal(["c-1"], settings.Current.CollapsedIn(id));
    }

    [Fact]
    public async Task AChosenFolder_IsTheOneImported_EvenWhenItComesBackLater()
    {
        string chosen = Path.Combine(_workspace.Installation, "drive");
        WriteSettings($$"""
            { "workspacePath": {{System.Text.Json.JsonSerializer.Serialize(chosen)}}, "lastListFile": "trip.json" }
            """);
        _workspace.WriteRaw("ignored.json", """{"name":"Ignored","categories":[]}""");

        (_, IReadOnlyList<WorkspaceProblem> problems) = await StartAsync();
        Assert.Equal(chosen, Assert.Single(problems).Path);
        Assert.Empty(await ListsAsync());

        Directory.CreateDirectory(chosen);
        await File.WriteAllTextAsync(Path.Combine(chosen, "trip.json"), Trip, Token);

        (ISettingsService settings, problems) = await StartAsync();
        Assert.Empty(problems);
        WorkspaceEntry trip = Assert.Single(await ListsAsync());
        Assert.Equal("Trip", trip.List.Name);
        Assert.Equal(trip.Id, settings.Current.LastListId);
    }

    [Fact]
    public async Task Catalogs_ComeInToo_WithTheirFoldedCategories()
    {
        _workspace.WriteRaw("trip.json", Trip);
        Directory.CreateDirectory(_workspace.CatalogRoot);
        await File.WriteAllTextAsync(
            Path.Combine(_workspace.CatalogRoot, "trip.json"),
            """{"name":"Trips","categories":[{"id":"c-7","name":"Bag","items":[{"text":"Book","done":true}]}]}""",
            Token);
        WriteSettings("""{ "collapsedCategories": { "trip.json": ["c-1"], "catalog:trip.json": ["c-7"] } }""");

        (ISettingsService settings, _) = await StartAsync();

        WorkspaceEntry list = Assert.Single(await ListsAsync());
        WorkspaceEntry catalog = Assert.Single(await _workspace.OpenCatalogStore().LoadAsync(Token));
        Assert.Equal("Trips", catalog.List.Name);
        Assert.False(catalog.List.Categories[0].Items[0].Done);
        Assert.Equal(["c-1"], settings.Current.CollapsedIn(list.Id));
        Assert.Equal(["c-7"], settings.Current.CollapsedIn(catalog.Id));
        Assert.Equal(2, settings.Current.CollapsedCategories.Count);
    }

    [Fact]
    public async Task AFileThatIsNotAList_IsReported()
    {
        string broken = _workspace.WriteRaw("broken.json", "{ nope");
        _workspace.WriteRaw("future.json", """{ "schemaVersion": 9, "name": "Demain", "categories": [] }""");

        (_, IReadOnlyList<WorkspaceProblem> problems) = await StartAsync();

        Assert.Equal(2, problems.Count);
        Assert.Equal(broken, problems[0].Path);
        Assert.Contains("newer version", problems[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ADatabaseOfAnEarlierVersion_IsReportedOnce_WhereItIsKept()
    {
        using (SqliteConnection connection = new($"Data Source={_workspace.Location.DatabasePath};Pooling=False"))
        {
            await connection.OpenAsync(Token);
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE lists (id TEXT); PRAGMA user_version = 1;";
            await command.ExecuteNonQueryAsync(Token);
        }

        (_, IReadOnlyList<WorkspaceProblem> problems) = await StartAsync();

        WorkspaceProblem problem = Assert.Single(problems);
        Assert.Equal(Path.Combine(_workspace.Installation, "tasks.v1.db"), problem.Path);
        Assert.True(File.Exists(problem.Path));
        Assert.Contains("earlier version", problem.Message, StringComparison.Ordinal);
        Assert.Empty(await ListsAsync());

        (_, problems) = await StartAsync();
        Assert.Empty(problems);
    }

    private async Task<(ISettingsService Settings, IReadOnlyList<WorkspaceProblem> Problems)> StartAsync()
    {
        SettingsService settings = new(_workspace.Location);
        Assert.Null(await settings.LoadAsync(Token));

        return (settings, await _workspace.Initializer(settings).InitializeAsync(Token));
    }

    private Task<IReadOnlyList<WorkspaceEntry>> ListsAsync() => _workspace.OpenStore().LoadAsync(Token);

    private void WriteSettings(string json) => File.WriteAllText(_workspace.Settings.SettingsPath, json);
}
