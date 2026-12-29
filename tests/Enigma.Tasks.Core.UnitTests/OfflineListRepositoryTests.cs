using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// In the shop there is no network: the lists are there, whatever is done to them reaches the server later, and what
/// others did meanwhile is not lost.
/// </summary>
public sealed class OfflineListRepositoryTests : IDisposable
{
    private const string NoNetwork = "The server could not be reached.";

    private static readonly RemoteDatabaseSettings Connection =
        new() { Host = "h", Database = "d", Username = "u", ProfileName = "Jo" };

    private readonly ManualTime _time = new();
    private readonly TempCore _core;

    /// <summary>
    /// Initialises a new instance: an application that uses the remote database, and has not asked it anything yet.
    /// </summary>
    public OfflineListRepositoryTests()
        => _core = new TempCore(services => services.AddSingleton<TimeProvider>(_time));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private OfflineListRepository Lists => _core.Get<OfflineListRepository>();

    private ServerStatus Status => _core.Get<ServerStatus>();

    private BreakableListRepository Server => _core.RemoteRepository;

    /// <inheritdoc />
    public void Dispose() => _core.Dispose();

    [Fact]
    public async Task WithoutAConnection_ItIsTheServersRepository_AndNothingIsCopied()
    {
        await _core.Get<ISettingsService>().UpdateAsync(settings => settings with { Database = DatabaseKind.Remote }, Token);
        await Lists.InsertAsync("a", ListKind.List, List("one"), Token);
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("a", List("one*"), 1, Token));
        Assert.Equal("one*", Assert.Single(await ReadAsync()).Items);
        Assert.Equal(ShareOutcome.UnknownUser, (await Lists.ShareAsync("a", "Nobody", Token)).Outcome);
        Assert.True(await Lists.StopSharingAsync("a", Token));
        Assert.True(await Lists.DeleteAsync("a", Token));

        Server.Failure = NoNetwork;

        await Assert.ThrowsAsync<ServerUnavailableException>(() => ReadAsync());
        Assert.False(Status.IsOffline);
        Assert.False(File.Exists(_core.Location.ServerCopyPath));
    }

    /// <summary>
    /// There is nothing to work from: showing no lists as if there were none would be a lie.
    /// </summary>
    [Fact]
    public async Task BeforeTheServerEverAnswered_ItsFailureIsTheAnswer()
    {
        await ConnectAsync();
        Server.Failure = NoNetwork;

        Assert.Equal(NoNetwork, (await Assert.ThrowsAsync<ServerUnavailableException>(() => ReadAsync())).Message);
        await Assert.ThrowsAsync<ServerUnavailableException>(
            () => Lists.InsertAsync("a", ListKind.List, List("one"), Token));
        Assert.True(Status.IsOffline);

        // It answers, but the lists were not read yet.
        Server.Failure = null;
        await Lists.InsertAsync("b", ListKind.List, List("two"), Token);
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("b", List("two*"), 1, Token));

        LetTimePass();
        Assert.Equal([("b", "two*")], await ReadAsync());
        Assert.False(Status.IsOffline);
    }

    [Fact]
    public async Task Offline_EverythingButSharingWorks_AndTheServerHasItAllAfterwards()
    {
        await StartAsync(("kept", "one"), ("ticked", "one, two"), ("deleted", "one"));
        GoOffline();

        Assert.Equal([("deleted", "one"), ("kept", "one"), ("ticked", "one, two")], await ReadAsync());
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("ticked", List("one*, two"), 1, Token));
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("ticked", List("one*, two*"), 2, Token));
        await Lists.InsertAsync("made", ListKind.List, List("new"), Token);
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("made", List("new, newer"), 1, Token));
        await Lists.InsertAsync("made and deleted", ListKind.List, List("new"), Token);
        Assert.True(await Lists.DeleteAsync("made and deleted", Token));
        Assert.True(await Lists.DeleteAsync("deleted", Token));
        await Lists.InsertAsync("tent", ListKind.Catalog, List("poles"), Token);

        Assert.Equal([("kept", "one"), ("made", "new, newer"), ("ticked", "one*, two*")], await ReadAsync());
        Assert.Equal([("deleted", "one"), ("kept", "one"), ("ticked", "one, two")], await OnServerAsync());

        ComeBack();
        Assert.Equal([("kept", "one"), ("made", "new, newer"), ("ticked", "one*, two*")], await ReadAsync());
        Assert.Equal([("tent", "poles")], await ReadAsync(ListKind.Catalog));

        Assert.Equal([("kept", "one"), ("made", "new, newer"), ("ticked", "one*, two*")], await OnServerAsync());
        Assert.Equal([("tent", "poles")], await OnServerAsync(ListKind.Catalog));
        Assert.Empty(_core.Reported);
    }

    /// <summary>
    /// Android ends the process, and the application starts again in the shop.
    /// </summary>
    [Fact]
    public async Task WhatWasDoneOffline_IsThereAfterARestart()
    {
        await StartAsync(("a", "one, two"));
        GoOffline();
        await Lists.UpdateAsync("a", List("one*, two"), 1, Token);

        ServerCopy reopened = new(_core.Location.ServerCopyPath);
        string scope = ServerCopy.ScopeOf(Connection)!;

        Assert.Equal("one*, two", Write(Assert.Single((await reopened.ReadAsync(scope, ListKind.List, Token))!).List));
        Assert.Single(await reopened.ReadPendingAsync(scope, ListKind.List, Token));
    }

    /// <summary>
    /// The case this is all for: ticking in the shop while somebody at home adds what was forgotten.
    /// </summary>
    [Fact]
    public async Task WhatBothChanged_IsMerged_OnBothSides()
    {
        await StartAsync(("a", "one, two"));
        await ShareWithJudithAsync("a");
        IListRepository judith = _core.ServerAs("Judith");
        GoOffline();
        await Lists.UpdateAsync("a", List("one*, two*"), 1, Token);
        await judith.UpdateAsync("a", List("one, two, three"), 1, Token);

        ComeBack();

        Assert.Equal([("a", "one*, two*, three")], await ReadAsync());
        Assert.Equal([("a", "one*, two*, three")], await OnServerAsync());

        // And from there on, as if nothing had happened.
        StoredList merged = Assert.Single(await Lists.GetAllAsync(ListKind.List, Token));
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("a", List("one*, two*, three*"), merged.Version, Token));
        Assert.Equal([("a", "one*, two*, three*")], await OnServerAsync());
    }

    [Fact]
    public async Task ASaveThatMeetsSomebodyElses_IsMerged_AndSaysSo()
    {
        await StartAsync(("a", "one, two"));
        await Elsewhere.UpdateAsync("a", List("one, two, three"), 1, Token);

        Assert.Equal(UpdateResult.Merged, await Lists.UpdateAsync("a", List("one*, two"), 1, Token));
        Assert.Equal([("a", "one*, two, three")], await OnServerAsync());

        // The list on screen was not read again yet, and is ticked further.
        Assert.Equal(UpdateResult.Merged, await Lists.UpdateAsync("a", List("one*, two*"), 1, Token));
        Assert.Equal([("a", "one*, two*, three")], await OnServerAsync());
        Assert.Equal([("a", "one*, two*, three")], await ReadAsync());
    }

    /// <summary>
    /// Somebody saves between the moment the lists are read and the moment the merge is sent.
    /// </summary>
    [Fact]
    public async Task SomebodyFaster_IsMergedToo()
    {
        await StartAsync(("a", "one, two"));
        await Elsewhere.UpdateAsync("a", List("one, two, three"), 1, Token);
        Server.BeforeChange = async () =>
        {
            Server.BeforeChange = null;
            await Elsewhere.UpdateAsync("a", List("one, two, three, four"), 2, Token);
        };
        GoOffline();
        await Lists.UpdateAsync("a", List("one*, two"), 1, Token);
        ComeBack();

        Assert.Equal([("a", "one*, two, three, four")], await ReadAsync());
        Assert.Equal([("a", "one*, two, three, four")], await OnServerAsync());
    }

    [Fact]
    public async Task ADeletedList_StaysDeleted_AndTheUserIsTold_WhenItHadChangedHere()
    {
        await StartAsync(("changed", "one"), ("unchanged", "one"), ("saved", "one"));
        GoOffline();
        await Lists.UpdateAsync("changed", List("one*"), 1, Token);
        await Elsewhere.DeleteAsync("changed", Token);
        await Elsewhere.DeleteAsync("unchanged", Token);

        ComeBack();

        Assert.Equal([("saved", "one")], await ReadAsync());
        Assert.Equal(
            ["\"List\" is not there any more: it was deleted, or is no longer shared with you."],
            _core.Reported);

        // Told by the save itself, when there is one.
        await Elsewhere.DeleteAsync("saved", Token);
        Assert.Equal(UpdateResult.Gone, await Lists.UpdateAsync("saved", List("one*"), 1, Token));
        Assert.Empty(await ReadAsync());
        Assert.Single(_core.Reported);
    }

    /// <summary>
    /// The server did what it was asked, and the network went away before it could say so.
    /// </summary>
    [Fact]
    public async Task AnAnswerThatIsLost_CostsNothing()
    {
        await StartAsync(("changed", "one, two"), ("deleted", "one"));

        Server.LostAnswer = NoNetwork;
        await Lists.InsertAsync("made", ListKind.List, List("new"), Token);
        Assert.True(Status.IsOffline);
        await Lists.UpdateAsync("made", List("new, newer"), 1, Token);
        LetTimePass();
        Assert.Equal([("changed", "one, two"), ("deleted", "one"), ("made", "new, newer")], await ReadAsync());

        Server.LostAnswer = NoNetwork;
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("changed", List("one*, two"), 1, Token));
        await Lists.UpdateAsync("changed", List("one*"), 2, Token);
        LetTimePass();
        Assert.Equal([("changed", "one*"), ("deleted", "one"), ("made", "new, newer")], await ReadAsync());

        Server.LostAnswer = NoNetwork;
        Assert.True(await Lists.DeleteAsync("deleted", Token));
        LetTimePass();
        Assert.Equal([("changed", "one*"), ("made", "new, newer")], await ReadAsync());

        Assert.Equal([("changed", "one*"), ("made", "new, newer")], await OnServerAsync());
        Assert.Empty(_core.Reported);
    }

    /// <summary>
    /// The same after a restart: nobody knows that anything was lost, and the list is saved before it was read.
    /// </summary>
    [Fact]
    public async Task AListTheServerAlreadyHas_IsNotAddedTwice()
    {
        await StartAsync();
        Server.LostAnswer = NoNetwork;
        await Lists.InsertAsync("a", ListKind.List, List("one"), Token);
        Status.Reset();

        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("a", List("one*"), 1, Token));

        Assert.Equal([("a", "one*")], await OnServerAsync());
        Assert.Equal([("a", "one*")], await ReadAsync());
    }

    [Fact]
    public async Task WhatTheServerDoesNotTake_IsKept_AndDoesNotHoldUpTheOthers()
    {
        await StartAsync(("a", "one"), ("b", "one"));
        Server.RefusedItem = "bad";

        await Assert.ThrowsAsync<ListRefusedException>(() => Lists.UpdateAsync("a", List("one, bad"), 1, Token));
        await Assert.ThrowsAsync<ListRefusedException>(
            () => Lists.InsertAsync("made", ListKind.List, List("bad"), Token));
        Assert.False(Status.IsOffline);

        GoOffline();
        await Lists.UpdateAsync("b", List("one*"), 1, Token);
        ComeBack();

        // The list that could not be made is not there: whoever made it was told.
        Assert.Equal([("a", "one, bad"), ("b", "one*")], await ReadAsync());
        Assert.Equal([("a", "one"), ("b", "one*")], await OnServerAsync());

        StoredList read = (await Lists.GetAllAsync(ListKind.List, Token)).Single(list => list.Id == "a");
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("a", List("one, good"), read.Version, Token));
        Assert.Equal([("a", "one, good"), ("b", "one*")], await OnServerAsync());
    }

    /// <summary>
    /// What was changed for one database never goes to another, and is still there when the first one comes back.
    /// </summary>
    [Fact]
    public async Task WithAnotherConnection_NothingIsSentThatWasNotMadeForIt()
    {
        await StartAsync(("a", "one"));
        GoOffline();
        await Lists.UpdateAsync("a", List("one*"), 1, Token);
        await Lists.InsertAsync("made", ListKind.List, List("new"), Token);

        ComeBack();
        ConnectionEditor editor = _core.Get<ConnectionEditor>();
        await editor.SaveAsync(Connection with { Database = "another" }, "secret", Token);
        await ReadAsync();

        Assert.Equal([("a", "one")], await OnServerAsync());

        await editor.SaveAsync(Connection, "secret", Token);
        await ReadAsync();

        Assert.Equal([("a", "one*"), ("made", "new")], await OnServerAsync());
    }

    /// <summary>
    /// A conversation with the former server is cut short: it neither goes on with the new one nor is waited for.
    /// </summary>
    [Fact]
    public async Task ChangingTheConnection_DoesNotWaitForAServerThatDoesNotAnswer()
    {
        await StartAsync(("a", "one"));
        TaskCompletionSource answer = new();
        Server.ReadGate = answer.Task;
        Task<IReadOnlyList<StoredList>> reading = Lists.GetAllAsync(ListKind.List, Token);
        Task<IReadOnlyList<StoredList>> waiting = Lists.GetAllAsync(ListKind.Catalog, Token);

        using (await _core.Get<ServerSync>().SuspendAsync(Token))
        {
            // Both are answered from the copy they were asked of.
            Assert.Equal("one", Write(Assert.Single(await reading).List));
            Assert.Empty(await waiting);
        }

        Server.ReadGate = Task.CompletedTask;
        Assert.Equal([("a", "one")], await ReadAsync());
    }

    [Fact]
    public async Task RemovingTheConnection_DropsTheCopy_ButForWhatWasNeverSent()
    {
        await StartAsync(("sent", "one"), ("changed", "one"));
        GoOffline();
        await Lists.UpdateAsync("changed", List("one*"), 1, Token);

        await _core.Get<ConnectionEditor>().RemoveAsync(Token);

        ServerCopy copy = _core.Get<ServerCopy>();
        string scope = ServerCopy.ScopeOf(Connection)!;
        Assert.Null(await copy.FindAsync(scope, "sent", Token));
        Assert.NotNull(await copy.FindAsync(scope, "changed", Token));
        Assert.Null(await copy.ReadAsync(scope, ListKind.List, Token));
        Assert.False(Status.IsOffline);
    }

    [Fact]
    public async Task Sharing_NeedsTheServer_AndSaysSo()
    {
        await StartAsync(("a", "one"));
        await _core.ServerAs("Judith").GetAllAsync(ListKind.List, Token);
        GoOffline();
        await Lists.InsertAsync("made", ListKind.List, List("new"), Token);

        const string refusal = "Sharing needs the remote database. " + NoNetwork;
        Assert.Equal(
            refusal,
            (await Assert.ThrowsAsync<ListStorageException>(() => Lists.ShareAsync("a", "Judith", Token))).Message);
        Assert.Equal(
            refusal,
            (await Assert.ThrowsAsync<ListStorageException>(() => Lists.StopSharingAsync("a", Token))).Message);

        // Even the one the server had never heard of.
        Server.Failure = null;
        Assert.Equal(["Judith"], (await Lists.ShareAsync("made", "judith", Token)).Sharing?.Members);
        Assert.Equal("new", Write(Assert.Single(await _core.ServerAs("Judith").GetAllAsync(ListKind.List, Token)).List));

        // Who has it is known offline too.
        Server.Failure = NoNetwork;
        Assert.Equal(["Judith"], (await SharingAsync("made")).Members);

        Server.Failure = null;
        Assert.True(await Lists.StopSharingAsync("made", Token));
        Assert.False(await Lists.StopSharingAsync("unknown", Token));
        Server.Failure = NoNetwork;
        Assert.Empty((await SharingAsync("made")).Members);
    }

    /// <summary>
    /// A weak network: each change is in the copy at once, not one server timeout after the other.
    /// </summary>
    [Fact]
    public async Task ASlowServer_IsNotWaitedForVeryLong()
    {
        await StartAsync(("a", "one, two"), ("b", "one"));
        TaskCompletionSource answer = new();
        Server.ChangeGate = answer.Task;

        Task<UpdateResult> first = Lists.UpdateAsync("a", List("one*, two"), 1, Token);
        await WaitForAsync(() => _time.Waiting > 0);
        _time.Advance(OfflineListRepository.Patience);
        Assert.Equal(UpdateResult.Saved, await first);

        // Nobody moves the clock for these.
        Assert.Equal(UpdateResult.Saved, await Lists.UpdateAsync("a", List("one*, two*"), 2, Token));
        await Lists.InsertAsync("made", ListKind.List, List("new"), Token);
        Assert.True(await Lists.DeleteAsync("b", Token));

        Task finished = Lists.FinishAsync(Token);
        Assert.False(finished.IsCompleted);
        Assert.Equal([("a", "one, two"), ("b", "one")], await OnServerAsync());

        answer.SetResult();
        await finished;

        Assert.Equal([("a", "one*, two*"), ("made", "new")], await OnServerAsync());
        Assert.False(Status.IsOffline);
    }

    /// <summary>
    /// The first of them finds out; the others do not each wait for the same silence.
    /// </summary>
    [Fact]
    public async Task ChangesThatWaitedForAServerThatFailed_AreNotSentOneByOne()
    {
        await StartAsync(("a", "one"), ("b", "one"));
        TaskCompletionSource answer = new();
        Server.ChangeGate = answer.Task;
        Task<UpdateResult> first = Lists.UpdateAsync("a", List("one*"), 1, Token);
        await WaitForAsync(() => _time.Waiting > 0);
        _time.Advance(OfflineListRepository.Patience);
        await first;
        await Lists.UpdateAsync("b", List("one*"), 1, Token);
        int calls = Server.Calls;

        Server.Failure = NoNetwork;
        answer.SetResult();
        await Lists.FinishAsync(Token);

        Assert.Equal(calls, Server.Calls);
        Assert.True(Status.IsOffline);

        ComeBack();
        Assert.Equal([("a", "one*"), ("b", "one*")], await ReadAsync());
        Assert.Equal([("a", "one*"), ("b", "one*")], await OnServerAsync());
    }

    [Fact]
    public async Task CancellingAChange_OnlyStopsTheWait()
    {
        await StartAsync(("a", "one"));
        TaskCompletionSource answer = new();
        Server.ChangeGate = answer.Task;
        using CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(Token);

        Task<UpdateResult> saving = Lists.UpdateAsync("a", List("one*"), 1, source.Token);
        await WaitForAsync(() => _time.Waiting > 0);
        await source.CancelAsync();

        Assert.Equal(UpdateResult.Saved, await saving);
        answer.SetResult();
        await Lists.FinishAsync(Token);
        Assert.Equal([("a", "one*")], await OnServerAsync());
    }

    /// <summary>
    /// The lists and the catalogs are read one after the other: a server that times out is waited for once.
    /// </summary>
    [Fact]
    public async Task AServerThatJustFailed_IsNotAskedAgainAtOnce()
    {
        await StartAsync(("a", "one"));
        Server.Failure = NoNetwork;
        await ReadAsync();
        int calls = Server.Calls;

        await ReadAsync(ListKind.Catalog);
        await Lists.UpdateAsync("a", List("one*"), 1, Token);
        Assert.Equal(calls, Server.Calls);

        LetTimePass();
        await ReadAsync();
        Assert.Equal(calls + 1, Server.Calls);

        // A connection that was just corrected is another matter.
        Server.Failure = null;
        await _core.Get<ConnectionEditor>().SaveAsync(Connection, "right this time", Token);
        Assert.Equal([("a", "one*")], await ReadAsync());
        Assert.False(Status.IsOffline);
    }

    [Fact]
    public async Task TheStatus_FollowsTheServer_AndSaysSoOnce()
    {
        List<(bool IsOffline, string? Reason, bool MayEnd)> seen = [];
        Status.Changed += (_, _) => seen.Add((Status.IsOffline, Status.Reason, Status.MayEnd));
        await StartAsync();
        Assert.Empty(seen);

        GoOffline();
        await ReadAsync();
        LetTimePass();
        await ReadAsync();
        await ReadAsync(ListKind.Catalog);

        // Another failure, that waiting will not mend.
        Server.Failure = null;
        Server.Rejection = "The server refused this user name or password.";
        LetTimePass();
        await ReadAsync();

        // The lists of this device need no server.
        ISettingsService settings = _core.Get<ISettingsService>();
        await settings.UpdateAsync(current => current with { Database = DatabaseKind.Local }, Token);
        await settings.UpdateAsync(current => current with { Database = DatabaseKind.Remote }, Token);

        Server.Rejection = null;
        LetTimePass();
        await ReadAsync();

        const string rejection = "The server refused this user name or password.";
        Assert.Equal(
            [
                (true, NoNetwork, true),
                (true, rejection, false),
                (false, null, false),
                (true, rejection, false),
                (false, null, false),
            ],
            seen);
        Assert.Equal(2, _core.Log.Entries.Count(entry => entry.Message == "Asking the remote database failed"));
    }

    /// <summary>
    /// What the applications see: the sentence that tells both changes were kept, and the lists read again.
    /// </summary>
    [Fact]
    public async Task TheStore_SaysThatBothChangesWereKept()
    {
        await StartAsync(("a", "one, two"));
        WorkspaceEntry entry = Assert.Single(await _core.Store.LoadAsync(Token));
        await Elsewhere.UpdateAsync("a", List("one, two, three"), 1, Token);
        entry.List.Categories[0].Items[0].Done = true;

        ListChangedElsewhereException refusal =
            await Assert.ThrowsAsync<ListChangedElsewhereException>(() => _core.Store.SaveAsync(entry, Token));

        Assert.Equal("Someone else changed \"List\" in the meantime: both changes were kept.", refusal.Message);
        Assert.False(refusal.IsGone);

        entry.List.Categories[0].Items[1].Done = true;
        await Assert.ThrowsAsync<ListChangedElsewhereException>(() => _core.Store.SaveAsync(entry, Token));
        Assert.Equal([("a", "one*, two*, three")], await OnServerAsync());
    }

    /// <summary>
    /// The copy failing is no silence of the server, and must not be shown as one.
    /// </summary>
    [Fact]
    public async Task ACopyThatCannotBeUsed_IsAnErrorOfItsOwn()
    {
        await ConnectAsync();
        Directory.CreateDirectory(_core.Location.ServerCopyPath);

        ListStorageException exception = await Assert.ThrowsAsync<ListStorageException>(() => ReadAsync());

        Assert.Contains("remote.db", exception.Message, StringComparison.Ordinal);
        Assert.False(Status.IsOffline);
    }

    private IListRepository Elsewhere => _core.Server;

    private static TaskList List(string items)
        => new("List", [new TaskCategory("c", "Category", items.Split(", ")
            .Select(item => new TaskItem(item.TrimEnd('*'), item.TrimEnd('*'), item.EndsWith('*'))))]);

    private static string Write(TaskList list)
        => string.Join(", ", list.Categories[0].Items.Select(item => item.Done ? item.Text + "*" : item.Text));

    private static async Task WaitForAsync(Func<bool> condition)
    {
        while (!condition())
        {
            await Task.Delay(1, Token);
        }
    }

    private async Task ConnectAsync()
        => await _core.Get<ISettingsService>().UpdateAsync(
            settings => settings with { Database = DatabaseKind.Remote, RemoteDatabase = Connection },
            Token);

    /// <summary>
    /// Puts lists on the server, and reads everything once.
    /// </summary>
    private async Task StartAsync(params (string Id, string Items)[] lists)
    {
        await ConnectAsync();

        foreach ((string id, string items) in lists)
        {
            await Elsewhere.InsertAsync(id, ListKind.List, List(items), Token);
        }

        await ReadAsync();
        await ReadAsync(ListKind.Catalog);
    }

    private async Task ShareWithJudithAsync(string id)
    {
        await _core.ServerAs("Judith").GetAllAsync(ListKind.List, Token);
        Assert.Equal(ShareOutcome.Shared, (await Lists.ShareAsync(id, "Judith", Token)).Outcome);
    }

    private void GoOffline() => Server.Failure = NoNetwork;

    private void ComeBack()
    {
        Server.Failure = null;
        LetTimePass();
    }

    private void LetTimePass() => _time.Advance(ServerStatus.Respite);

    private async Task<(string Id, string Items)[]> ReadAsync(ListKind kind = ListKind.List)
        => Describe(await Lists.GetAllAsync(kind, Token));

    private async Task<(string Id, string Items)[]> OnServerAsync(ListKind kind = ListKind.List)
        => Describe(await Elsewhere.GetAllAsync(kind, Token));

    private async Task<ListSharing> SharingAsync(string id)
        => (await Lists.GetAllAsync(ListKind.List, Token)).Single(list => list.Id == id).Sharing;

    private static (string Id, string Items)[] Describe(IEnumerable<StoredList> lists)
        => [.. lists.Select(list => (list.Id, Write(list.List))).OrderBy(list => list.Id, StringComparer.Ordinal)];
}
