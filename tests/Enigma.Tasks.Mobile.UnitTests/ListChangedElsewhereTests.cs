using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// What the shell does when a save is refused because the list changed, or went away, elsewhere.
/// </summary>
/// <remarks>
/// Headless because the failure comes from the thread the write ran on, and reaches the shell through
/// the dispatcher.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class ListChangedElsewhereTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void AListChangedElsewhere_IsReadAgainAndStaysOpen()
    {
        using TempApp app = new(RecordingNavigation.Register);

        fixture.RunAsync(async () =>
        {
            WorkspaceEntry stale = await StartAsync(app);
            ChecklistPageViewModel page = app.Get<ChecklistPageViewModel>();
            await ChangeElsewhereAsync(app, stale.Id, "Theirs");

            await ChangeAsync(app, stale);
            await WaitUntil(() => app.Get<NotificationService>().IsVisible);

            IActiveListService lists = app.Get<IActiveListService>();
            Assert.NotSame(stale, lists.Current);
            Assert.Equal(stale.Id, lists.Current?.Id);
            Assert.Equal("Theirs", page.Title);
            Assert.Equal(
                "Someone else changed \"Liste Judith\" in the meantime, so your last change was not saved. The lists were read again.",
                app.Get<NotificationService>().Message);
            Assert.Empty(Navigation(app).Resets);
        });
    }

    [Fact]
    public void AListDeletedElsewhere_LeavesItsPage()
    {
        using TempApp app = new(RecordingNavigation.Register);

        fixture.RunAsync(async () =>
        {
            WorkspaceEntry stale = await StartAsync(app);
            await app.OpenElsewhere().DeleteAsync(stale.Id);

            await ChangeAsync(app, stale);
            await WaitUntil(() => Navigation(app).Resets.Count > 0);

            Assert.Equal([ShellPage.Lists], Navigation(app).Resets);
            Assert.Empty(app.Get<IActiveListService>().Entries);
            Assert.Equal(
                "\"Liste Judith\" is not there any more: it was deleted, or is no longer shared with you. The lists were read again.",
                app.Get<NotificationService>().Message);
        });
    }

    [Fact]
    public void RenamingAListChangedElsewhere_ReadsItAgain()
    {
        using TempApp app = new(RecordingNavigation.Register);

        fixture.RunAsync(async () =>
        {
            WorkspaceEntry stale = await StartAsync(app);
            await ChangeElsewhereAsync(app, stale.Id, "Theirs");

            Assert.False(await app.Get<IListActions>().RenameAsync(stale, "Mine"));

            Assert.Equal("Theirs", app.Get<IActiveListService>().Current?.List.Name);
            Assert.EndsWith("The lists were read again.", app.Get<NotificationService>().Message, StringComparison.Ordinal);
        });
    }

    private static async Task<WorkspaceEntry> StartAsync(TempApp app)
    {
        app.AddList(TestLists.ReadJudithJson());
        await app.Get<ShellViewModel>().InitializeAsync();
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry entry = lists.Entries.Single();
        lists.Open(entry);

        return entry;
    }

    private static Task ChangeAsync(TempApp app, WorkspaceEntry entry)
    {
        IActiveListService lists = app.Get<IActiveListService>();
        entry.List.Categories.Add(new TaskCategory("c-x", "Mine"));
        lists.Touch();

        return lists.FlushAsync();
    }

    private static async Task ChangeElsewhereAsync(TempApp app, string id, string name)
    {
        IListRepository elsewhere = app.OpenElsewhere();
        StoredList stored = (await elsewhere.GetAllAsync(ListKind.List)).Single(list => list.Id == id);
        stored.List.Name = name;

        Assert.Equal(UpdateResult.Saved, await elsewhere.UpdateAsync(id, stored.List, stored.Version));
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The application did not get there in time.");
            await Task.Delay(5);
        }
    }

    private static RecordingNavigation Navigation(TempApp app) => (RecordingNavigation)app.Get<INavigationService>();
}
