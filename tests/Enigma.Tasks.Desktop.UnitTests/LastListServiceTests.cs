using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What the desktop adds to the lists: the one that was open last time opens again, and no other does by itself.
/// </summary>
public sealed class LastListServiceTests
{
    [Fact]
    public async Task ReloadAsync_OpensNothingWhenNothingWasOpenBefore()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);

        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Avignon", "Zanzibar"], app.Lists.Entries.Select(entry => entry.List.Name));
        Assert.Null(app.Lists.Current);
    }

    [Fact]
    public async Task ReloadAsync_ReopensTheListThatWasOpenLastTime()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        WorkspaceEntry zanzibar = await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);

        await app.Settings.UpdateAsync(
            settings => settings with { LastListId = zanzibar.Id },
            TestContext.Current.CancellationToken);

        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Zanzibar", app.Lists.Current?.List.Name);
    }

    [Fact]
    public async Task ReloadAsync_OpensNothingWhenTheRememberedListIsGone()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await app.Settings.UpdateAsync(
            settings => settings with { LastListId = "gone" },
            TestContext.Current.CancellationToken);

        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);

        Assert.Null(app.Lists.Current);
    }

    [Fact]
    public async Task Open_RemembersTheChoice_AndForgettingItOpensNoOther()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);
        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);
        WorkspaceEntry zanzibar = app.Lists.Entries[1];

        app.Lists.Open(zanzibar);
        Assert.Equal(zanzibar.Id, await RememberedAsync(app));

        app.Lists.Forget(zanzibar);
        Assert.Null(app.Lists.Current);
        Assert.Null(await RememberedAsync(app));

        // Back and forth, faster than the settings are written: the last one counts.
        app.Lists.Open(zanzibar);
        app.Lists.Open(app.Lists.Entries[0]);
        Assert.Equal(app.Lists.Entries[0].Id, await RememberedAsync(app));
    }

    /// <summary>
    /// Whoever went back to all the lists stays there: at the next refresh, and at the next start.
    /// </summary>
    [Fact]
    public async Task GoingBackToAllTheLists_IsRememberedToo()
    {
        using TempApp app = new();
        WorkspaceEntry entry = await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);
        app.Lists.Open(app.Lists.Entries[0]);
        Assert.Equal(entry.Id, await RememberedAsync(app));

        app.Lists.Open(null);
        Assert.Null(await RememberedAsync(app));

        await app.Lists.RefreshAsync(TestContext.Current.CancellationToken);
        Assert.Null(app.Lists.Current);
    }

    /// <summary>
    /// The list is on screen: that it could not be remembered is for the log.
    /// </summary>
    [Fact]
    public async Task Open_WhenItCannotBeRemembered_StillOpens()
    {
        using TempApp app = new();
        WorkspaceEntry entry = await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        app.BreakSettings();

        app.Lists.Open(entry);

        Assert.Same(entry, app.Lists.Current);
        Assert.IsType<SettingsNotSavedException>(
            (await app.Log.WaitForAsync(1, TestContext.Current.CancellationToken)).Exception);
        Assert.Empty(app.InfoBar.Shown);
    }

    /// <summary>
    /// The Catalogs page starts on its cards.
    /// </summary>
    [Fact]
    public async Task ACatalog_IsNeverOpenedByItself()
    {
        using TempApp app = new();
        await app.CatalogStore.CreateAsync("Holidays", TestContext.Current.CancellationToken);
        await app.CatalogStore.CreateAsync("Winter", TestContext.Current.CancellationToken);
        await app.Catalogs.ReloadAsync(TestContext.Current.CancellationToken);
        Assert.Null(app.Catalogs.Current);

        app.Catalogs.Open(app.Catalogs.Entries[0]);
        app.Catalogs.Forget(app.Catalogs.Entries[0]);

        Assert.Null(app.Catalogs.Current);
        Assert.Null(await RememberedAsync(app));
    }

    /// <summary>
    /// A server that is down closes the open list, and does not make the application forget which one it was.
    /// </summary>
    [Fact]
    public async Task AfterADatabaseThatFailed_TheListThatWasOpenOpensAgain()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Avignon", TestContext.Current.CancellationToken);
        await app.Store.CreateAsync("Zanzibar", TestContext.Current.CancellationToken);
        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);
        app.Lists.Open(app.Lists.Entries[1]);
        await RememberedAsync(app);

        app.RemoteRepository.Failure = "The server could not be reached.";
        await app.Switcher.UseAsync(DatabaseKind.Remote, TestContext.Current.CancellationToken);
        Assert.Null(app.Lists.Current);

        await app.Switcher.UseAsync(DatabaseKind.Local, TestContext.Current.CancellationToken);
        Assert.Equal("Zanzibar", app.Lists.Current?.List.Name);
    }

    [Fact]
    public async Task TheOtherDatabase_OpensNoList_AndTheFirstOneFindsItsOwnAgain()
    {
        using TempApp app = new();
        await app.Store.CreateAsync("Here", TestContext.Current.CancellationToken);
        await app.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), TestContext.Current.CancellationToken);
        await app.Lists.ReloadAsync(TestContext.Current.CancellationToken);
        app.Lists.Open(app.Lists.Entries[0]);

        await app.Switcher.UseAsync(DatabaseKind.Remote, TestContext.Current.CancellationToken);
        Assert.Equal("There", Assert.Single(app.Lists.Entries).List.Name);
        Assert.Null(app.Lists.Current);

        await app.Switcher.UseAsync(DatabaseKind.Local, TestContext.Current.CancellationToken);
        Assert.Equal("Here", app.Lists.Current?.List.Name);
    }

    /// <summary>
    /// Reads which list is remembered, once the changes made before are in the settings.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <returns>The list's identity.</returns>
    private static async Task<string?> RememberedAsync(TempApp app)
    {
        // The settings change one at a time: this one, which changes nothing, comes after the others.
        await app.Settings.UpdateAsync(settings => settings, TestContext.Current.CancellationToken);

        return app.Settings.Current.LastListId;
    }
}
