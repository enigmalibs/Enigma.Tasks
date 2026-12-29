using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// A whole database to a file, and a file into a database.
/// </summary>
public sealed class BackupServiceTests : IDisposable
{
    private readonly TempWorkspace _workspace = new();
    private readonly TempWorkspace _other = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose()
    {
        _workspace.Dispose();
        _other.Dispose();
    }

    [Fact]
    public async Task AnEmptyDatabase_GivesAValidFile()
    {
        string path = Path.Combine(_workspace.Installation, "backup.json");

        Assert.Equal(new BackupSummary(0, 0), await Service(_workspace).ExportAsync(path, Token));

        BackupContent read = BackupFile.Read(await File.ReadAllTextAsync(path, Token), _workspace.Json);
        Assert.Empty(read.Lists);
        Assert.Empty(read.Catalogs);
    }

    [Fact]
    public async Task ExportThenImportThenExport_GivesTheSameBytes_ToAPathAndToAStream()
    {
        await FillAsync(_workspace);
        string path = Path.Combine(_workspace.Installation, "backup.json");
        Assert.Equal(new BackupSummary(2, 1), await Service(_workspace).ExportAsync(path, Token));
        byte[] first = await File.ReadAllBytesAsync(path, Token);

        Assert.Equal(new BackupSummary(2, 1), await Service(_other).ImportAsync(path, Token));

        using MemoryStream again = new();
        Assert.Equal(new BackupSummary(2, 1), await Service(_other).ExportAsync(again, Token));
        Assert.Equal(first, again.ToArray());
        Assert.Equal((byte)'{', first[0]);
    }

    [Fact]
    public async Task ImportingTwice_AddsEverythingTwice_AndChangesNothing()
    {
        await FillAsync(_workspace);
        IReadOnlyList<WorkspaceEntry> before = await _workspace.Store.LoadAsync(Token);
        using MemoryStream file = new();
        await Service(_workspace).ExportAsync(file, Token);

        file.Position = 0;
        await Service(_workspace).ImportAsync(file, Token);
        file.Position = 0;
        await Service(_workspace).ImportAsync(file, Token);

        IReadOnlyList<WorkspaceEntry> after = await _workspace.Store.LoadAsync(Token);
        Assert.Equal(6, after.Count);
        Assert.Equal(3, (await _workspace.CatalogStore.LoadAsync(Token)).Count);

        foreach (WorkspaceEntry entry in before)
        {
            WorkspaceEntry same = Assert.Single(after, candidate => candidate.Id == entry.Id);
            Assert.Equal(ListJsonSerializer.Serialize(entry.List), ListJsonSerializer.Serialize(same.List));
            Assert.Equal(entry.Version, same.Version);
        }
    }

    [Fact]
    public async Task ABadList_MeansThatNothingIsAdded()
    {
        const string Text = """
            {
              "format": "enigma-tasks-backup",
              "lists": [ { "name": "Good", "categories": [] } ],
              "catalogs": [ { "name": "Bad" } ]
            }
            """;

        await Assert.ThrowsAsync<ListValidationException>(
            () => Service(_workspace).ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(Text)), Token));

        Assert.Empty(await _workspace.Store.LoadAsync(Token));
        Assert.Empty(await _workspace.CatalogStore.LoadAsync(Token));
    }

    [Fact]
    public async Task ACatalog_ComesBackAsACatalog_Unticked()
    {
        const string Text = """
            {
              "format": "enigma-tasks-backup",
              "catalogs": [ { "name": "Holidays", "categories": [ { "name": "C", "items": [ { "text": "I", "done": true } ] } ] } ]
            }
            """;

        await Service(_workspace).ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(Text)), Token);

        Assert.Empty(await _workspace.Store.LoadAsync(Token));
        WorkspaceEntry catalog = Assert.Single(await _workspace.CatalogStore.LoadAsync(Token));
        Assert.False(catalog.List.Categories.Single().Items.Single().Done);
    }

    [Theory]
    [InlineData(BackupFile.MaxBytes, "This file is not JSON.")]
    [InlineData(BackupFile.MaxBytes + 1, "This file is too large to be a backup (more than 16 MB).")]
    public async Task AFileThatIsTooLarge_IsNotReadToTheEnd(int size, string message)
    {
        ListValidationException refusal = await Assert.ThrowsAsync<ListValidationException>(
            () => Service(_workspace).ImportAsync(new MemoryStream(new byte[size]), Token));

        Assert.Equal(message, refusal.Message);
    }

    [Fact]
    public async Task ADatabaseThatFailsPartWay_KeepsWhatWasAdded()
    {
        TempDatabase database = new();
        BreakableListRepository repository = new(database.Repository);
        ListTextReader reader = new(_workspace.Json, new MarkdownListSerializer(_workspace.Operations));
        await FillAsync(_workspace);
        using MemoryStream file = new();
        await Service(_workspace).ExportAsync(file, Token);
        file.Position = 0;
        BackupService service = new(
            new WorkspaceStore(database.Repository, _workspace.Operations, reader),
            new CatalogStore(repository, _workspace.Operations, reader),
            _workspace.Json);
        repository.Failure = "The server went away.";

        ListStorageException failure = await Assert.ThrowsAnyAsync<ListStorageException>(() => service.ImportAsync(file, Token));

        Assert.Equal("The server went away.", failure.Message);
        Assert.Equal(2, (await database.Repository.GetAllAsync(ListKind.List, Token)).Count);
        database.Dispose();
    }

    private static BackupService Service(TempWorkspace workspace)
        => new(workspace.Store, workspace.CatalogStore, workspace.Json);

    private static async Task FillAsync(TempWorkspace workspace)
    {
        await workspace.Store.ImportTextAsync(TestLists.ReadJudithJson(), Token);
        await workspace.Store.AddAsync(
            new TaskList("Épicerie", [new TaskCategory("c1", "Fruit", [new TaskItem("i1", "Pommes", true)])]),
            Token);
        await workspace.CatalogStore.AddAsync(
            new TaskList("Holidays", [new TaskCategory("c1", "Clothes", [new TaskItem("i1", "Hat", false)])]),
            Token);
    }
}
