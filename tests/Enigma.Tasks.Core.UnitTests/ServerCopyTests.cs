using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The copy of the server's lists: what is here, what the server had, and nothing lost between the two.
/// </summary>
public sealed class ServerCopyTests : IDisposable
{
    private const string Jo = "db.example.com:5432/tasks\njo";
    private const string Judith = "db.example.com:5432/tasks\njudith";

    private readonly TempDatabase _temp = new();
    private readonly ServerCopy _copy;

    /// <summary>
    /// Initialises a new instance over a file that is not there yet.
    /// </summary>
    public ServerCopyTests() => _copy = Reopen();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task BeforeTheServerGaveAKind_ThereIsNoCopyOfIt()
    {
        await _copy.ReceiveAsync(Jo, ListKind.Catalog, [], Token);

        Assert.Null(await _copy.ReadAsync(Jo, ListKind.List, Token));
        Assert.False(await _copy.IsCompleteAsync(Jo, ListKind.List, Token));
        Assert.Empty((await _copy.ReadAsync(Jo, ListKind.Catalog, Token))!);
        Assert.True(await _copy.IsCompleteAsync(Jo, ListKind.Catalog, Token));
    }

    /// <summary>
    /// Nothing is trimmed, refused or given another identity, as the reader of the exported files does.
    /// </summary>
    [Fact]
    public async Task WhatTheServerGave_IsThereAsItWas_AfterARestart()
    {
        ListSharing sharing = new(false, "Judith", ["Jo", "Zoé"]);
        TaskList list = new(" Été \"2026\" ", [
            new TaskCategory("c-1", "", [new TaskItem("i-1", "  thé; vert\t☕ ", true), new TaskItem("i-2", "")]),
            new TaskCategory("c-2", "Vide"),
        ]);
        await _copy.ReceiveAsync(Jo, ListKind.List, [new StoredList("a", list, 7, sharing)], Token);

        StoredList read = Assert.Single((await Reopen().ReadAsync(Jo, ListKind.List, Token))!);

        Assert.True(list.HasSameContentAs(read.List));
        Assert.Equal(("a", 7), (read.Id, read.Version));
        Assert.Equal((false, "Judith"), (read.Sharing.IsOwner, read.Sharing.OwnerName));
        Assert.Equal(["Jo", "Zoé"], read.Sharing.Members);
        Assert.Empty(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
    }

    [Fact]
    public async Task ASavedList_IsPending_UntilTheServerTookIt()
    {
        await ReceiveAsync(Stored("a", 3, "apples"));

        Assert.Equal(UpdateResult.Saved, await _copy.SaveAsync(Jo, "a", List("apples*"), 3, Token));

        CopiedList pending = Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
        Assert.Equal(("apples*", 4), (Write(pending.List), pending.Version));
        Assert.Equal(("apples", 3), (Write(pending.ServerList!), pending.ServerVersion));
        Assert.True(pending.IsPending);

        Assert.False(await _copy.SettleAsync(Jo, "a", pending.List, pending.List, 4, Token));

        Assert.Empty(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
        Assert.Equal(("apples*", 4), await ReadAsync("a"));
        Assert.False((await _copy.FindAsync(Jo, "a", Token))!.IsPending);
    }

    /// <summary>
    /// A tick that is taken back leaves nothing to send.
    /// </summary>
    [Fact]
    public async Task AChangeThatWasUndone_IsNotPending()
    {
        await ReceiveAsync(Stored("a", 1, "apples"));

        await _copy.SaveAsync(Jo, "a", List("apples*"), 1, Token);
        await _copy.SaveAsync(Jo, "a", List("apples"), 2, Token);

        Assert.Empty(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
        Assert.Equal(("apples", 3), await ReadAsync("a"));
    }

    [Fact]
    public async Task AListMadeHere_IsPendingAtVersion1_WithNothingOnTheServer()
    {
        await _copy.ReceiveAsync(Jo, ListKind.Catalog, [], Token);
        await _copy.AddAsync(Jo, "new", ListKind.Catalog, List("tent"), Token);

        CopiedList pending = Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.Catalog, Token));
        StoredList read = Assert.Single((await _copy.ReadAsync(Jo, ListKind.Catalog, Token))!);

        Assert.Null(pending.ServerList);
        Assert.Equal((ListKind.Catalog, 1, 0), (pending.Kind, pending.Version, pending.ServerVersion));
        Assert.Equal(ListSharing.Private.IsOwner, read.Sharing.IsOwner);
        Assert.Empty(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
    }

    [Fact]
    public async Task ADeletedList_IsOutOfSight_AndPending_UntilItIsRemoved()
    {
        await ReceiveAsync(Stored("a", 1, "apples"));

        Assert.True(await _copy.DeleteAsync(Jo, "a", Token));
        Assert.False(await _copy.DeleteAsync(Jo, "a", Token));
        Assert.False(await _copy.DeleteAsync(Jo, "unknown", Token));

        Assert.Empty((await _copy.ReadAsync(Jo, ListKind.List, Token))!);
        Assert.True(Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token)).IsDeleted);
        Assert.Equal(UpdateResult.Gone, await _copy.SaveAsync(Jo, "a", List("pears"), 1, Token));

        // The server still has it: it was not told yet.
        await ReceiveAsync(Stored("a", 1, "apples"));
        Assert.Empty((await _copy.ReadAsync(Jo, ListKind.List, Token))!);

        await _copy.RemoveAsync(Jo, "a", Token);
        Assert.Null(await _copy.FindAsync(Jo, "a", Token));
    }

    [Fact]
    public async Task ReceivingTheServersLists_UpdatesAndRemoves_ButNeverWhatIsPending()
    {
        await ReceiveAsync(
            Stored("same", 1, "one"), Stored("changed", 1, "one"), Stored("gone", 1, "one"),
            Stored("mine", 1, "one"), Stored("mine too", 1, "one"));
        await _copy.SaveAsync(Jo, "mine", List("one*"), 1, Token);
        await _copy.SaveAsync(Jo, "mine too", List("one*"), 1, Token);

        await ReceiveAsync(
            Stored("same", 1, "one"), Stored("changed", 5, "one, two"),
            Stored("mine", 5, "two"), Stored("new", 9, "nine"));

        Assert.Equal(("one", 1), await ReadAsync("same"));
        Assert.Equal(("one, two", 2), await ReadAsync("changed"));
        Assert.Equal(("one*", 2), await ReadAsync("mine"));
        Assert.Equal(("one*", 2), await ReadAsync("mine too"));
        Assert.Equal(("nine", 9), await ReadAsync("new"));
        Assert.Equal(5, (await _copy.ReadAsync(Jo, ListKind.List, Token))!.Count);

        // What a merge starts from is still what the change was made to.
        Assert.Equal("one", Write((await _copy.FindAsync(Jo, "mine", Token))!.ServerList!));
    }

    /// <summary>
    /// A server that was put back to an earlier backup: its versions went down, and it is still right.
    /// </summary>
    [Fact]
    public async Task AnEarlierVersionOfTheServer_IsTakenToo()
    {
        await ReceiveAsync(Stored("a", 8, "one, two"));
        await ReceiveAsync(Stored("a", 2, "one"));

        Assert.Equal(("one", 9), await ReadAsync("a"));
        Assert.Equal(2, (await _copy.FindAsync(Jo, "a", Token))!.ServerVersion);
    }

    /// <summary>
    /// Sharing a list does not change its version: whatever shows it has nothing to rebuild.
    /// </summary>
    [Fact]
    public async Task WhoHasAList_ChangesWithoutItsVersion()
    {
        await ReceiveAsync(Stored("a", 1, "one"));

        await _copy.SetSharingAsync(Jo, "a", new ListSharing(true, "Jo", ["Judith"]), Token);
        StoredList shared = Assert.Single((await _copy.ReadAsync(Jo, ListKind.List, Token))!);
        Assert.Equal(["Judith"], shared.Sharing.Members);
        Assert.Equal(1, shared.Version);

        await ReceiveAsync(Stored("a", 1, "one"));
        StoredList again = Assert.Single((await _copy.ReadAsync(Jo, ListKind.List, Token))!);
        Assert.Empty(again.Sharing.Members);
        Assert.Equal(1, again.Version);
    }

    /// <summary>
    /// The user goes on ticking while a change is on its way.
    /// </summary>
    [Fact]
    public async Task WhatChangedWhileAListWasBeingSent_IsKept_AndStillPending()
    {
        await ReceiveAsync(Stored("a", 1, "one, two, three"));
        await _copy.SaveAsync(Jo, "a", List("one*, two, three"), 1, Token);
        TaskList sent = Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token)).List;
        await _copy.SaveAsync(Jo, "a", List("one*, two*, three"), 2, Token);

        // The server had something else, so what it took is a merge.
        Assert.True(await _copy.SettleAsync(Jo, "a", sent, List("one*, two, three, four"), 6, Token));

        CopiedList left = Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
        Assert.Equal("one*, two*, three, four", Write(left.List));
        Assert.Equal(("one*, two, three, four", 6), (Write(left.ServerList!), left.ServerVersion));
        Assert.Equal(4, left.Version);
    }

    [Fact]
    public async Task AListDeletedWhileItWasBeingSent_StaysDeleted_AndPending()
    {
        await ReceiveAsync(Stored("a", 1, "one"));
        await _copy.SaveAsync(Jo, "a", List("one*"), 1, Token);
        await _copy.DeleteAsync(Jo, "a", Token);

        await _copy.SettleAsync(Jo, "a", List("one*"), List("one*"), 2, Token);

        CopiedList pending = Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
        Assert.Equal((true, 2), (pending.IsDeleted, pending.ServerVersion));
        Assert.False(await _copy.SettleAsync(Jo, "unknown", List("one"), List("one"), 1, Token));
    }

    /// <summary>
    /// The server's lists arrive between a tick and its save, 400 ms later: the tick was made to what was on screen.
    /// </summary>
    [Fact]
    public async Task AChangeMadeToWhatWasThereJustBefore_IsMerged()
    {
        await ReceiveAsync(Stored("a", 1, "one, two"));
        await ReceiveAsync(Stored("a", 2, "one, two, three"));

        Assert.Equal(UpdateResult.Merged, await _copy.SaveAsync(Jo, "a", List("one*, two"), 1, Token));
        Assert.Equal(("one*, two, three", 3), await ReadAsync("a"));

        // The list on screen was not read again yet, and changes again.
        Assert.Equal(UpdateResult.Merged, await _copy.SaveAsync(Jo, "a", List("one*, two*"), 1, Token));
        Assert.Equal(("one*, two*, three", 4), await ReadAsync("a"));

        Assert.Equal(UpdateResult.Saved, await _copy.SaveAsync(Jo, "a", List("one*, two*, three*"), 4, Token));
        Assert.Equal(UpdateResult.Gone, await _copy.SaveAsync(Jo, "unknown", List("nothing"), 1, Token));
        Assert.Equal(("one*, two*, three*", 5), await ReadAsync("a"));
    }

    /// <summary>
    /// Two windows of the application, each going on from what it has.
    /// </summary>
    [Fact]
    public async Task ChangesMadeToDifferentVersions_AreMerged_EachFromItsOwn()
    {
        await ReceiveAsync(Stored("a", 1, "one, two, three"));

        Assert.Equal(UpdateResult.Saved, await _copy.SaveAsync(Jo, "a", List("one, two*, three"), 1, Token));
        Assert.Equal(UpdateResult.Merged, await _copy.SaveAsync(Jo, "a", List("one*, two, three"), 1, Token));
        Assert.Equal(UpdateResult.Merged, await _copy.SaveAsync(Jo, "a", List("one, two*, three*"), 2, Token));

        Assert.Equal(("one*, two*, three*", 4), await ReadAsync("a"));
    }

    [Fact]
    public async Task AChangeMadeToAVersionNobodyRemembers_IsRefused()
    {
        await ReceiveAsync(Stored("a", 1, "one"));

        for (int version = 1; version <= 25; version++)
        {
            await _copy.SaveAsync(Jo, "a", List($"one, {version}"), version, Token);
        }

        Assert.Equal(UpdateResult.Changed, await _copy.SaveAsync(Jo, "a", List("nothing"), 1, Token));
        Assert.Equal(UpdateResult.Changed, await _copy.SaveAsync(Jo, "a", List("nothing"), 99, Token));
        Assert.Equal(("one, 25", 26), await ReadAsync("a"));
        Assert.Equal(UpdateResult.Merged, await _copy.SaveAsync(Jo, "a", List("one*, 9"), 10, Token));
        Assert.Equal(("one*, 25", 27), await ReadAsync("a"));
    }

    [Fact]
    public async Task OnePersonsLists_AreNeverSeenByAnother()
    {
        await ReceiveAsync(Stored("a", 1, "one"));
        await _copy.SaveAsync(Jo, "a", List("one*"), 1, Token);

        Assert.Null(await _copy.ReadAsync(Judith, ListKind.List, Token));
        await _copy.ReceiveAsync(Judith, ListKind.List, [Stored("a", 4, "four")], Token);

        Assert.Equal(("one*", 2), await ReadAsync("a"));
        Assert.Empty(await _copy.ReadPendingAsync(Judith, ListKind.List, Token));
        Assert.Equal(UpdateResult.Saved, await _copy.SaveAsync(Judith, "a", List("four*"), 4, Token));
        Assert.True(await _copy.DeleteAsync(Judith, "a", Token));
        Assert.Equal(("one*", 2), await ReadAsync("a"));
    }

    [Fact]
    public async Task ForgettingTheOthers_KeepsWhatWasNeverSent()
    {
        await ReceiveAsync(Stored("sent", 1, "one"), Stored("pending", 1, "one"));
        await _copy.SaveAsync(Jo, "pending", List("one*"), 1, Token);
        await _copy.ReceiveAsync(Judith, ListKind.List, [Stored("hers", 1, "one")], Token);

        await _copy.ForgetOthersAsync(Judith, Token);

        Assert.Null(await _copy.ReadAsync(Jo, ListKind.List, Token));
        Assert.Null(await _copy.FindAsync(Jo, "sent", Token));
        Assert.Equal("one*", Write(Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token)).List));
        Assert.Single((await _copy.ReadAsync(Judith, ListKind.List, Token))!);

        await _copy.ForgetOthersAsync(null, Token);

        Assert.Null(await _copy.ReadAsync(Judith, ListKind.List, Token));
        Assert.Null(await _copy.FindAsync(Judith, "hers", Token));
        Assert.Single(await _copy.ReadPendingAsync(Jo, ListKind.List, Token));
    }

    /// <summary>
    /// Two windows of the application, or a refresh and a tick at the same moment.
    /// </summary>
    [Fact]
    public async Task ChangesMadeAtTheSameTime_AreAllThere()
    {
        await ReceiveAsync([.. Enumerable.Range(0, 20).Select(index => Stored($"{index}", 1, "one"))]);

        await Task.WhenAll(Enumerable.Range(0, 20).Select(index => Task.Run(
            () => Reopen().SaveAsync(Jo, $"{index}", List("one*"), 1, Token),
            Token)));

        Assert.Equal(20, (await _copy.ReadPendingAsync(Jo, ListKind.List, Token)).Count);
    }

    /// <summary>
    /// What tells two copies apart is whose lists they are, not how the server is reached.
    /// </summary>
    [Fact]
    public void AScope_IsAPersonInADatabase()
    {
        RemoteDatabaseSettings connection = new()
        {
            Host = "db.example.com",
            Database = "tasks",
            Username = "me",
            ProfileName = "Jo",
        };

        Assert.Equal(Jo, ServerCopy.ScopeOf(connection));

        Assert.All(
            new List<RemoteDatabaseSettings>
            {
                connection with { Host = "DB.example.com" },
                connection with { ProfileName = " JO " },
                connection with { Username = "somebody" },
                connection with { PasswordSaved = true },
                connection with { Parameters = "Timeout=5;SSL Mode=Require" },
            },
            same => Assert.Equal(Jo, ServerCopy.ScopeOf(same)));

        Assert.All(
            new List<RemoteDatabaseSettings>
            {
                connection with { Host = "db2.example.com" },
                connection with { Port = 5433 },
                connection with { Database = "Tasks" },
                connection with { ProfileName = "Judith" },
                connection with { Parameters = "Search Path=other" },
                connection with { Parameters = "Options=-c search_path=other" },
            },
            other => Assert.NotEqual(Jo, ServerCopy.ScopeOf(other)));

        Assert.All(
            new List<RemoteDatabaseSettings?>
            {
                null,
                connection with { Host = "" },
                connection with { ProfileName = "" },
                connection with { Parameters = "Nonsense=1" },
            },
            unusable => Assert.Null(ServerCopy.ScopeOf(unusable)));
    }

    [Fact]
    public void TheCopy_IsBesideTheListsOfThisDevice_AndIsNotTheSameFile()
    {
        DataLocation location = new(Path.Combine("data", "settings.json"), Path.Combine("data", "tasks.db"), "lists");

        Assert.Equal(Path.Combine("data", "remote.db"), location.ServerCopyPath);
    }

    private static StoredList Stored(string id, int version, string items)
        => new(id, List(items), version, new ListSharing(true, "Jo", []));

    /// <summary>
    /// Makes a list of one category from "item, ticked item*".
    /// </summary>
    private static TaskList List(string items)
        => new("List", [new TaskCategory("c", "Category", items.Split(", ")
            .Select(item => new TaskItem(item.TrimEnd('*'), item.TrimEnd('*'), item.EndsWith('*'))))]);

    private static string Write(TaskList list)
        => string.Join(", ", list.Categories[0].Items.Select(item => item.Done ? item.Text + "*" : item.Text));

    private ServerCopy Reopen() => new(Path.Combine(_temp.Folder, "nested", "remote.db"));

    private Task ReceiveAsync(params StoredList[] lists) => _copy.ReceiveAsync(Jo, ListKind.List, lists, Token);

    private async Task<(string Items, int Version)> ReadAsync(string id)
    {
        StoredList list = (await _copy.ReadAsync(Jo, ListKind.List, Token))!.Single(list => list.Id == id);

        return (Write(list.List), list.Version);
    }
}
