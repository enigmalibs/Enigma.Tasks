using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The catalogs: the lists' store over the other kind, unticking what comes in and keeping the list
/// format unchanged.
/// </summary>
public sealed class CatalogStoreTests : IDisposable
{
    private readonly TempWorkspace _workspace = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _workspace.Dispose();

    [Fact]
    public async Task ListsAndCatalogs_NeverSeeEachOther()
    {
        await _workspace.Store.CreateAsync("Courses", Token);
        await _workspace.CatalogStore.CreateAsync("Vacances", Token);

        Assert.Equal(["Courses"], (await _workspace.OpenStore().LoadAsync(Token)).Select(entry => entry.List.Name));
        Assert.Equal(["Vacances"], (await _workspace.OpenCatalogStore().LoadAsync(Token)).Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task ImportAsync_OfATickedList_GivesACatalogWithNothingTicked_ThatIsStillAValidListFile()
    {
        await _workspace.CatalogStore.ImportAsync(TestLists.JudithJsonPath, Token);

        TaskList stored = Assert.Single(await _workspace.OpenCatalogStore().LoadAsync(Token)).List;
        Assert.Equal("Liste Judith", stored.Name);
        Assert.Equal(new ListProgress(0, 94), ListProgress.Of(stored));

        string expected = TestLists.ReadJudithJson().TrimEnd('\n')
            .Replace("\"done\": true", "\"done\": false", StringComparison.Ordinal);
        using MemoryStream exported = new();
        await _workspace.CatalogStore.ExportAsync(stored, exported, ListFormat.Json, Token);
        exported.Position = 0;

        WorkspaceEntry asList = await _workspace.Store.ImportAsync(exported, Token);
        Assert.Equal(expected, ListJsonSerializer.Serialize(asList.List));
    }

    [Fact]
    public async Task ImportAsync_IntoTheLists_StillKeepsTheTicks()
        => Assert.Equal(80, ListProgress.Of((await _workspace.Store.ImportAsync(TestLists.JudithJsonPath, Token)).List).Done);

    [Fact]
    public async Task DuplicateAsync_GivesACopyWithNothingTicked()
    {
        WorkspaceEntry entry = await _workspace.CatalogStore.AddAsync(TestLists.Sample(_workspace.Ids), Token);
        ListOperations.SetAllDone(entry.List, done: true);

        WorkspaceEntry copy = await _workspace.CatalogStore.DuplicateAsync(entry, Token);

        Assert.Equal("Essai (copy)", copy.List.Name);
        Assert.Equal(new ListProgress(0, 3), ListProgress.Of(copy.List));
        Assert.Empty(await _workspace.Store.LoadAsync(Token));
    }

    [Fact]
    public async Task AddAsync_UnticksTheCatalog_AndTheListsKeepTheirTicks()
    {
        WorkspaceEntry catalog = await _workspace.CatalogStore.AddAsync(TestLists.Sample(_workspace.Ids), Token);
        WorkspaceEntry list = await _workspace.Store.AddAsync(TestLists.Sample(_workspace.Ids), Token);

        Assert.Equal(new ListProgress(0, 3), ListProgress.Of(catalog.List));
        Assert.Equal(new ListProgress(1, 3), ListProgress.Of(list.List));
    }
}
