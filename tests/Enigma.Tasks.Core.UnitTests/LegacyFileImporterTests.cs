using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Legacy;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Moving to the database loses no list, duplicates none, and touches no file.
/// </summary>
public sealed class LegacyFileImporterTests : IDisposable
{
    private readonly TempDatabase _database = new();
    private readonly string _lists;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public LegacyFileImporterTests()
    {
        _lists = Path.Combine(_database.Folder, "lists");
        Directory.CreateDirectory(_lists);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private LegacyFolder Lists => new(_lists, ListKind.List);

    /// <inheritdoc />
    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task EveryList_ComesIn_AndItsFileStaysAsItWas()
    {
        string json = TestLists.ReadJudithJson();
        string file = Write("liste-judith.json", json);
        Write("trip.json", """{"name":"Trip","categories":[]}""");
        Write("notes.txt", "not a list file");

        LegacyImportResult result = await _database.Importer().ImportAsync(Lists, Token);

        Assert.True(result.IsFinished);
        Assert.Empty(result.Problems);
        Assert.Equal(["liste-judith.json", "trip.json"], result.Imported.Keys.Order());

        IReadOnlyList<StoredList> stored = await Stored(ListKind.List);
        Assert.Equal(2, stored.Count);
        Assert.Equal(json, ListJsonSerializer.Serialize(stored.Single(list => list.Id == result.Imported["liste-judith.json"]).List));
        Assert.Equal(json, await File.ReadAllTextAsync(file, Token));
    }

    [Fact]
    public async Task ASecondStart_ImportsNothing_ButStillKnowsWhichFileBecameWhichList()
    {
        Write("trip.json", """{"name":"Trip","categories":[]}""");
        LegacyImportResult first = await _database.Importer().ImportAsync(Lists, Token);
        await _database.Repository.DeleteAsync(first.Imported["trip.json"], Token);

        // Such as an export saved there: the folder is just a folder now.
        Write("later.json", """{"name":"Later","categories":[]}""");
        LegacyImportResult second = await _database.Importer().ImportAsync(Lists, Token);

        Assert.True(second.IsFinished);
        Assert.Equal(first.Imported, second.Imported);
        Assert.Empty(await Stored(ListKind.List));
    }

    [Fact]
    public async Task AFileThatIsNotAList_IsReported_AndDoesNotStopTheOthers()
    {
        string broken = Write("broken.json", "{ nope");
        Write("trip.json", """{"name":"Trip","categories":[]}""");

        LegacyImportResult result = await _database.Importer().ImportAsync(Lists, Token);

        WorkspaceProblem problem = Assert.Single(result.Problems);
        Assert.Equal(broken, problem.Path);
        Assert.Equal("{ nope", await File.ReadAllTextAsync(broken, Token));
        Assert.Single(await Stored(ListKind.List));
        Assert.True(result.IsFinished);
    }

    [Fact]
    public async Task AFileThatCannotBeOpened_IsTriedAgain_WithoutRepeatingTheOthers()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Uses Unix file modes.");
        Assert.SkipWhen(Environment.UserName == "root", "Root can open anything.");

        Write("one.json", """{"name":"One","categories":[]}""");
        string locked = Write("two.json", """{"name":"Two","categories":[]}""");
        SetMode(locked, UnixFileMode.None);

        LegacyImportResult first = await _database.Importer().ImportAsync(Lists, Token);
        Assert.False(first.IsFinished);
        Assert.Equal(locked, Assert.Single(first.Problems).Path);

        SetMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite);

        LegacyImportResult second = await _database.Importer().ImportAsync(Lists, Token);
        Assert.True(second.IsFinished);
        Assert.Equal(2, second.Imported.Count);
        Assert.Equal(["One", "Two"], (await Stored(ListKind.List)).Select(list => list.List.Name).Order());
    }

    [Fact]
    public async Task AFolderThatIsNotThere_IsLookedForAgain()
    {
        Directory.Delete(_lists);

        LegacyImportResult absent = await _database.Importer().ImportAsync(Lists, Token);
        Assert.False(absent.IsFinished);
        Assert.Empty(absent.Problems);

        // The drive is back.
        Directory.CreateDirectory(_lists);
        Write("trip.json", """{"name":"Trip","categories":[]}""");

        Assert.True((await _database.Importer().ImportAsync(Lists, Token)).IsFinished);
        Assert.Single(await Stored(ListKind.List));
    }

    [Fact]
    public async Task Catalogs_AreKeptApart_AndNothingInThemIsTicked()
    {
        Write("holidays.json", """{"name":"Holidays","categories":[{"name":"Bag","items":[{"text":"Book","done":true}]}]}""");

        await _database.Importer().ImportAsync(new LegacyFolder(_lists, ListKind.Catalog), Token);

        TaskList catalog = Assert.Single(await Stored(ListKind.Catalog)).List;
        Assert.False(catalog.Categories[0].Items[0].Done);
        Assert.Empty(await Stored(ListKind.List));

        // Finishing with the catalogs says nothing about the lists.
        Assert.Single((await _database.Importer().ImportAsync(Lists, Token)).Imported);
    }

    private static void SetMode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    private Task<IReadOnlyList<StoredList>> Stored(ListKind kind) => _database.Reopen().GetAllAsync(kind, Token);

    private string Write(string name, string content)
    {
        string path = Path.Combine(_lists, name);
        File.WriteAllText(path, content);

        return path;
    }
}
