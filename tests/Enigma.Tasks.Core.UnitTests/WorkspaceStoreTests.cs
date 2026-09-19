using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The folder of list files the application works out of: what it writes, what it refuses to
/// touch, and what it hands back.
/// </summary>
public sealed class WorkspaceStoreTests
{
    [Fact]
    public async Task CreateAsync_WritesAFileNamedAfterTheList()
    {
        using TempWorkspace workspace = new();

        WorkspaceEntry entry = await workspace.Store.CreateAsync("Liste Judith", TestContext.Current.CancellationToken);

        Assert.Equal("liste-judith.json", entry.FileName);
        Assert.True(File.Exists(entry.Path));
        Assert.Equal(
            ListJsonSerializer.Serialize(entry.List),
            await File.ReadAllTextAsync(entry.Path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CreateAsync_NumbersASecondListOfTheSameName()
    {
        using TempWorkspace workspace = new();

        WorkspaceEntry first = await workspace.Store.CreateAsync("Vacances", TestContext.Current.CancellationToken);
        WorkspaceEntry second = await workspace.Store.CreateAsync("Vacances", TestContext.Current.CancellationToken);

        Assert.Equal("vacances.json", first.FileName);
        Assert.Equal("vacances-2.json", second.FileName);
    }

    [Fact]
    public async Task SaveAsync_LeavesNoTemporaryFileBehind()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);

        workspace.Operations.AddCategory(entry.List, "Habits");
        await workspace.Store.SaveAsync(entry, TestContext.Current.CancellationToken);

        Assert.Empty(Directory.EnumerateFiles(workspace.Root, "*.tmp"));
        Assert.Contains("Habits", await File.ReadAllTextAsync(entry.Path, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadAsync_ReadsEveryListOrderedByName()
    {
        using TempWorkspace workspace = new();
        await workspace.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);
        await workspace.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await workspace.Store.CreateAsync("montréal", TestContext.Current.CancellationToken);

        WorkspaceLoadResult result = await workspace.Store.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Avignon", "montréal", "Zanzibar"], result.Entries.Select(entry => entry.List.Name));
        Assert.Empty(result.Problems);
    }

    [Fact]
    public async Task LoadAsync_IgnoresFilesThatAreNotLists()
    {
        using TempWorkspace workspace = new();
        await workspace.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);
        workspace.WriteRaw("notes.md", "# Pas une liste enregistrée");
        workspace.WriteRaw("photo.png", "not json either");

        WorkspaceLoadResult result = await workspace.Store.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Single(result.Entries);
        Assert.Empty(result.Problems);
    }

    [Fact]
    public async Task LoadAsync_ReportsABrokenFileAndLeavesItExactlyWhereItIs()
    {
        using TempWorkspace workspace = new();
        await workspace.Store.CreateAsync("Bonne", TestContext.Current.CancellationToken);
        const string Broken = "{ \"categories\": [ { \"name\": ";
        string brokenPath = workspace.WriteRaw("cassee.json", Broken);

        WorkspaceLoadResult result = await workspace.Store.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Single(result.Entries);
        WorkspaceProblem problem = Assert.Single(result.Problems);
        Assert.Equal(brokenPath, problem.Path);
        Assert.StartsWith("Fichier JSON illisible", problem.Message, StringComparison.Ordinal);
        Assert.Equal(Broken, await File.ReadAllTextAsync(brokenPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoadAsync_ReportsAFileFromANewerVersionWithoutTouchingIt()
    {
        using TempWorkspace workspace = new();
        workspace.WriteRaw("future.json", """{ "schemaVersion": 9, "name": "Demain", "categories": [] }""");

        WorkspaceLoadResult result = await workspace.Store.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Empty(result.Entries);
        Assert.Contains("version plus récente", Assert.Single(result.Problems).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImportAsync_CopiesAListInAndLeavesTheSourceAlone()
    {
        using TempWorkspace workspace = new();
        string source = TestLists.JudithJsonPath;
        string before = await File.ReadAllTextAsync(source, TestContext.Current.CancellationToken);

        WorkspaceEntry entry = await workspace.Store.ImportAsync(source, TestContext.Current.CancellationToken);

        Assert.Equal("Liste Judith", entry.List.Name);
        Assert.Equal(94, ListProgress.Of(entry.List).Total);
        Assert.Equal(workspace.Root, Path.GetDirectoryName(entry.Path));
        Assert.Equal(before, await File.ReadAllTextAsync(source, TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// The compatibility claim, end to end: a file the web app wrote goes into the workspace and
    /// comes back out of it byte for byte.
    /// </summary>
    [Fact]
    public async Task ImportAsync_OfAWebAppFile_WritesItBackUnchanged()
    {
        using TempWorkspace workspace = new();

        WorkspaceEntry entry = await workspace.Store.ImportAsync(
            TestLists.JudithJsonPath,
            TestContext.Current.CancellationToken);

        Assert.Equal(
            TestLists.ReadJudithJson().TrimEnd('\n'),
            await File.ReadAllTextAsync(entry.Path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ImportAsync_ReadsAMarkdownFileAndStoresItAsJson()
    {
        using TempWorkspace workspace = new();

        WorkspaceEntry entry = await workspace.Store.ImportAsync(
            TestLists.JudithMarkdownPath,
            TestContext.Current.CancellationToken);

        Assert.Equal("liste-judith.json", entry.FileName);
        Assert.Equal(87, ListProgress.Of(entry.List).Total);
        Assert.StartsWith(
            "{\n  \"schemaVersion\": 1",
            await File.ReadAllTextAsync(entry.Path, TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImportTextAsync_TakesAPastedList()
    {
        using TempWorkspace workspace = new();

        WorkspaceEntry entry = await workspace.Store.ImportTextAsync(
            "# Collée\n\n## Une\n\n- [x] A\n",
            TestContext.Current.CancellationToken);

        Assert.Equal("Collée", entry.List.Name);
        Assert.Equal("collee.json", entry.FileName);
        Assert.True(entry.List.Categories[0].Items[0].Done);
    }

    [Fact]
    public async Task ImportTextAsync_OfSomethingThatIsNotAList_ThrowsAndWritesNothing()
    {
        using TempWorkspace workspace = new();

        await Assert.ThrowsAsync<ListValidationException>(
            () => workspace.Store.ImportTextAsync("bonjour", TestContext.Current.CancellationToken));

        Assert.Empty(Directory.EnumerateFiles(workspace.Root));
    }

    [Fact]
    public async Task ExportAsync_WritesBothFormatsOutsideTheWorkspace()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.ImportAsync(
            TestLists.JudithJsonPath,
            TestContext.Current.CancellationToken);

        string jsonPath = Path.Combine(workspace.Installation, "exports", "liste-judith.json");
        string markdownPath = Path.Combine(workspace.Installation, "exports", "liste-judith.md");

        await workspace.Store.ExportAsync(entry.List, jsonPath, ListFormat.Json, TestContext.Current.CancellationToken);
        await workspace.Store.ExportAsync(entry.List, markdownPath, ListFormat.Markdown, TestContext.Current.CancellationToken);

        Assert.Equal(
            TestLists.ReadJudithJson().TrimEnd('\n'),
            await File.ReadAllTextAsync(jsonPath, TestContext.Current.CancellationToken));
        Assert.StartsWith(
            "# Liste Judith\n\n## Habits\n",
            await File.ReadAllTextAsync(markdownPath, TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task DuplicateAsync_CopiesTheListIntoItsOwnFileWithFreshIdentifiers()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Voyage", TestContext.Current.CancellationToken);
        TaskCategory category = workspace.Operations.AddCategory(entry.List, "Habits");
        workspace.Operations.AddItem(entry.List, category.Id, "Bodys");
        await workspace.Store.SaveAsync(entry, TestContext.Current.CancellationToken);

        WorkspaceEntry copy = await workspace.Store.DuplicateAsync(entry, TestContext.Current.CancellationToken);

        Assert.Equal("Voyage (copie)", copy.List.Name);
        Assert.Equal("voyage-copie.json", copy.FileName);
        Assert.Equal("Bodys", copy.List.Categories[0].Items[0].Text);
        Assert.NotEqual(entry.List.Categories[0].Id, copy.List.Categories[0].Id);
        Assert.True(File.Exists(entry.Path));
    }

    [Fact]
    public async Task RenameAsync_MovesTheFileWithTheList()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Avant", TestContext.Current.CancellationToken);
        string oldPath = entry.Path;

        Assert.True(await workspace.Store.RenameAsync(entry, "Après le voyage", TestContext.Current.CancellationToken));

        Assert.Equal("apres-le-voyage.json", entry.FileName);
        Assert.False(File.Exists(oldPath));
        Assert.Contains(
            "\"name\": \"Après le voyage\"",
            await File.ReadAllTextAsync(entry.Path, TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task RenameAsync_RefusesANameThatChangesNothing()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);

        Assert.False(await workspace.Store.RenameAsync(entry, "  Essai  ", TestContext.Current.CancellationToken));
        Assert.False(await workspace.Store.RenameAsync(entry, "   ", TestContext.Current.CancellationToken));
        Assert.Equal("essai.json", entry.FileName);
    }

    [Fact]
    public async Task RenameAsync_DoesNotCollideWithItsOwnFile()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);

        Assert.True(await workspace.Store.RenameAsync(entry, "ESSAI !", TestContext.Current.CancellationToken));

        Assert.Equal("essai.json", entry.FileName);
        Assert.Single(Directory.EnumerateFiles(workspace.Root, "*.json"));
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheFileOnceAndSaysSo()
    {
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);

        Assert.True(await workspace.Store.DeleteAsync(entry, TestContext.Current.CancellationToken));
        Assert.False(await workspace.Store.DeleteAsync(entry, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(entry.Path));
    }

    [Fact]
    public async Task LoadAsync_CreatesTheWorkspaceFolderWhenItIsNotThereYet()
    {
        using TempWorkspace workspace = new();
        Directory.Delete(workspace.Root, recursive: true);

        WorkspaceLoadResult result = await workspace.Store.LoadAsync(TestContext.Current.CancellationToken);

        Assert.True(Directory.Exists(workspace.Root));
        Assert.Empty(result.Entries);
    }
}
