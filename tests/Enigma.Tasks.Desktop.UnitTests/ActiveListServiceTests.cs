using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The service every page observes: which lists there are, which one is open, and when a change
/// reaches the disk.
/// </summary>
public sealed class ActiveListServiceTests
{
    [Fact]
    public async Task ReloadAsync_OpensTheFirstListWhenNothingWasOpenBefore()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);

        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Avignon", "Zanzibar"], app.Lists.Entries.Select(entry => entry.List.Name));
        Assert.Equal("Avignon", app.Lists.Current?.List.Name);
    }

    [Fact]
    public async Task ReloadAsync_ReopensTheListThatWasOpenLastTime()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        WorkspaceEntry zanzibar = await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);

        await app.Settings.UpdateAsync(
            settings => settings with { LastListFile = zanzibar.FileName },
            TestContext.Current.CancellationToken);

        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Zanzibar", app.Lists.Current?.List.Name);
    }

    [Fact]
    public async Task ReloadAsync_FallsBackWhenTheRememberedListIsGone()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await app.Settings.UpdateAsync(
            settings => settings with { LastListFile = "disparue.json" },
            TestContext.Current.CancellationToken);

        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Avignon", app.Lists.Current?.List.Name);
    }

    [Fact]
    public async Task ReloadAsync_HandsBackTheFilesItCouldNotRead()
    {
        using TempApp app = new();
        app.WriteRaw("cassee.json", "{ nope");

        Assert.Single(await app.Lists.ReloadAsync(TestContext.Current.CancellationToken));
        Assert.Empty(app.Lists.Entries);
        Assert.Null(app.Lists.Current);
    }

    [Fact]
    public async Task OpenAsync_RemembersTheChoice()
    {
        using TempApp app = new();
        WorkspaceEntry entry = await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        int announced = 0;
        app.Lists.CurrentChanged += (_, _) => announced++;

        await app.Lists.OpenAsync(entry, TestContext.Current.CancellationToken);
        await app.Lists.OpenAsync(entry, TestContext.Current.CancellationToken);

        Assert.Equal(1, announced);
        Assert.Equal(entry.FileName, app.Settings.Current.LastListFile);
    }

    [Fact]
    public async Task TrackAndForget_KeepTheListsOrderedAndAnnounced()
    {
        using TempApp app = new();
        int announced = 0;
        app.Lists.EntriesChanged += (_, _) => announced++;

        WorkspaceEntry zanzibar = await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);
        WorkspaceEntry avignon = await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);

        app.Lists.Track(zanzibar);
        app.Lists.Track(avignon);

        Assert.Equal(["Avignon", "Zanzibar"], app.Lists.Entries.Select(entry => entry.List.Name));

        app.Lists.Forget(avignon);

        Assert.Equal(["Zanzibar"], app.Lists.Entries.Select(entry => entry.List.Name));
        Assert.Equal(3, announced);
    }

    [Fact]
    public async Task Resort_PutsARenamedListBackInOrder()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await app.Store.CreateAsync("Bordeaux", TestContext.Current.CancellationToken);
        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        // Renaming goes through the entry the service holds: reading the workspace builds fresh
        // entries, so the one handed back by CreateAsync is a different object by now.
        WorkspaceEntry avignon = app.Lists.Entries[0];
        await app.Store.RenameAsync(avignon, "Zanzibar", TestContext.Current.CancellationToken);
        app.Lists.Resort();

        Assert.Equal(["Bordeaux", "Zanzibar"], app.Lists.Entries.Select(entry => entry.List.Name));
    }

    [Fact]
    public async Task Touch_ThenFlush_PutsTheChangeOnDisk()
    {
        using TempApp app = new();
        WorkspaceEntry entry = await app.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);
        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        TaskCategory category = app.Operations.AddCategory(app.Lists.Current!.List, "Habits");
        app.Operations.AddItem(app.Lists.Current.List, category.Id, "Bodys");
        app.Lists.Touch();

        await app.Lists.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Contains(
            "Bodys",
            await File.ReadAllTextAsync(entry.Path, TestContext.Current.CancellationToken),
            System.StringComparison.Ordinal);
    }

    [Fact]
    public async Task Touch_WithNothingOpen_DoesNothing()
    {
        using TempApp app = new();

        app.Lists.Touch();

        await app.Lists.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Empty(Directory.EnumerateFiles(app.Root));
    }
}
