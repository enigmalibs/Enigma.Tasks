using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The database keeps a list exactly as it was given, and never half of one.
/// </summary>
public sealed class SqlListRepositoryTests : IDisposable
{
    private readonly TempDatabase _database = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task ANewDatabase_IsCreatedOnFirstUse_AndIsEmpty()
    {
        Assert.False(File.Exists(_database.File));

        Assert.Empty(await _database.Repository.GetAllAsync(ListKind.List, Token));
        Assert.Empty(await _database.Repository.GetAllAsync(ListKind.Catalog, Token));

        Assert.True(File.Exists(_database.File));
    }

    [Fact]
    public async Task TheReferenceList_ComesBackByteForByte()
    {
        string json = TestLists.ReadJudithJson();

        await _database.Repository.InsertAsync(
            "one",
            ListKind.List,
            new ListJsonSerializer(new ListIdGenerator()).Deserialize(json),
            Token);

        StoredList stored = Assert.Single(await _database.Reopen().GetAllAsync(ListKind.List, Token));
        Assert.Equal("one", stored.Id);
        Assert.Equal(json, ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task Update_ReplacesTheContent_OrderIncluded()
    {
        TaskList list = TestLists.Sample(new SequentialIdGenerator());
        await _database.Repository.InsertAsync("one", ListKind.List, list, Token);

        list.Name = "L'été — \"à deux\"; DROP TABLE lists;";
        list.Categories.Reverse();
        list.Categories[1].Items.Reverse();
        list.Categories[0].Items.Clear();

        Assert.Equal(UpdateResult.Saved, await _database.Repository.UpdateAsync("one", list, version: 1, Token));

        StoredList stored = Assert.Single(await _database.Reopen().GetAllAsync(ListKind.List, Token));
        Assert.Equal(ListJsonSerializer.Serialize(list), ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task Update_OfADeletedList_DoesNotBringItBack()
    {
        TaskList list = TestLists.Sample(new SequentialIdGenerator());
        await _database.Repository.InsertAsync("one", ListKind.List, list, Token);

        Assert.True(await _database.Repository.DeleteAsync("one", Token));
        Assert.Equal(UpdateResult.Gone, await _database.Repository.UpdateAsync("one", list, version: 1, Token));
        Assert.False(await _database.Repository.DeleteAsync("one", Token));

        Assert.Empty(await _database.Repository.GetAllAsync(ListKind.List, Token));
    }

    [Fact]
    public async Task Delete_TakesTheContentWithIt_AndLeavesTheOthers()
    {
        // The same file imported twice: every identifier inside is the same in both lists.
        await _database.Repository.InsertAsync("one", ListKind.List, TestLists.Sample(new SequentialIdGenerator()), Token);
        await _database.Repository.InsertAsync("two", ListKind.List, TestLists.Sample(new SequentialIdGenerator()), Token);

        await _database.Repository.DeleteAsync("one", Token);

        StoredList left = Assert.Single(await _database.Repository.GetAllAsync(ListKind.List, Token));
        Assert.Equal("two", left.Id);
        Assert.Equal(3, left.List.Categories.Sum(category => category.Items.Count));
        Assert.Equal(2L, Scalar("SELECT COUNT(*) FROM categories;"));
        Assert.Equal(3L, Scalar("SELECT COUNT(*) FROM items;"));
    }

    [Fact]
    public async Task Kinds_DoNotSeeEachOther()
    {
        await _database.Repository.InsertAsync("one", ListKind.List, new TaskList("Trip"), Token);
        await _database.Repository.InsertAsync("two", ListKind.Catalog, new TaskList("Holidays"), Token);

        Assert.Equal("Trip", Assert.Single(await _database.Repository.GetAllAsync(ListKind.List, Token)).List.Name);
        Assert.Equal("Holidays", Assert.Single(await _database.Repository.GetAllAsync(ListKind.Catalog, Token)).List.Name);
    }

    [Fact]
    public async Task AWriteThatFails_LeavesTheListAsItWas()
    {
        TaskList list = TestLists.Sample(new SequentialIdGenerator());
        await _database.Repository.InsertAsync("one", ListKind.List, list, Token);
        string before = ListJsonSerializer.Serialize(list);

        // Two items with one identifier: the second one is refused, half-way through the save.
        list.Categories[1].Items.Add(new TaskItem(list.Categories[0].Items[0].Id, "Again"));

        await Assert.ThrowsAsync<ListRefusedException>(() => _database.Repository.UpdateAsync("one", list, version: 1, Token));

        StoredList stored = Assert.Single(await _database.Repository.GetAllAsync(ListKind.List, Token));
        Assert.Equal(before, ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task ConcurrentWriters_AllLand()
    {
        await Task.WhenAll(Enumerable.Range(0, 20).Select(index => _database.Reopen().InsertAsync(
            index.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ListKind.List,
            TestLists.Sample(new SequentialIdGenerator()),
            Token)));

        IReadOnlyList<StoredList> all = await _database.Repository.GetAllAsync(ListKind.List, Token);
        Assert.Equal(20, all.Count);
        Assert.All(all, stored => Assert.Equal(2, stored.List.Categories.Count), throwIfEmpty: true);
    }

    [Fact]
    public async Task ALongList_ComesBackWhole_AndInOrder()
    {
        TaskList list = new("Long");

        for (int i = 0; i < 3; i++)
        {
            TaskCategory category = new($"c{i}", $"Category {i}");

            for (int j = 0; j < 150; j++)
            {
                category.Items.Add(new TaskItem($"i{i}-{j}", $"Item {j}", done: j % 3 == 0));
            }

            list.Categories.Add(category);
        }

        await _database.Repository.InsertAsync("one", ListKind.List, list, Token);

        StoredList stored = Assert.Single(await _database.Repository.GetAllAsync(ListKind.List, Token));
        Assert.Equal(450, stored.List.Categories.Sum(category => category.Items.Count));
        Assert.Equal(ListJsonSerializer.Serialize(list), ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task EveryoneSeesTheirOwnLists()
    {
        await _database.OpenAs("Anna").InsertAsync("one", ListKind.List, new TaskList("Hers"), Token);
        await _database.OpenAs("Bob").InsertAsync("two", ListKind.List, new TaskList("His"), Token);

        Assert.Equal("one", Assert.Single(await _database.OpenAs("Anna").GetAllAsync(ListKind.List, Token)).Id);
        Assert.Equal("two", Assert.Single(await _database.OpenAs("Bob").GetAllAsync(ListKind.List, Token)).Id);
    }

    [Theory]
    [InlineData("ANNA")]
    [InlineData(" anna ")]
    public async Task OneName_HoweverItIsTyped_IsOnePerson(string typed)
    {
        await _database.OpenAs("Anna").InsertAsync("one", ListKind.List, new TaskList("Hers"), Token);

        Assert.Single(await _database.OpenAs(typed).GetAllAsync(ListKind.List, Token));
        Assert.Equal("Anna", Scalar("SELECT group_concat(name) FROM users;"));
    }

    [Theory]
    [InlineData(" ", "Enter your name.")]
    [InlineData("12345678901234567890123456789012345678901", "A name can be 40 characters at most.")]
    [InlineData("An\nna", "A name cannot contain line breaks or control characters.")]
    public async Task ANameThatCannotBeUsed_IsRefused(string name, string reason)
    {
        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => _database.OpenAs(name).GetAllAsync(ListKind.List, Token));

        Assert.Equal(reason, refusal.Message);
        Assert.Equal(0L, Scalar("SELECT COUNT(*) FROM users;"));
    }

    [Fact]
    public async Task AnotherPersonsList_CanBeNeitherSavedNorDeleted()
    {
        TaskList list = TestLists.Sample(new SequentialIdGenerator());
        await _database.OpenAs("Anna").InsertAsync("one", ListKind.List, list, Token);
        string before = ListJsonSerializer.Serialize(list);

        Assert.Equal(UpdateResult.Gone, await _database.OpenAs("Bob").UpdateAsync("one", new TaskList("Mine now"), version: 1, Token));
        Assert.False(await _database.OpenAs("Bob").StopSharingAsync("one", Token));
        Assert.False(await _database.OpenAs("Bob").DeleteAsync("one", Token));

        StoredList stored = Assert.Single(await _database.OpenAs("Anna").GetAllAsync(ListKind.List, Token));
        Assert.Equal(before, ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task EachSave_IsTheNextVersion()
    {
        await _database.Repository.InsertAsync("one", ListKind.List, new TaskList("Trip"), Token);
        Assert.Equal(1, (await SingleAsync(_database.Repository)).Version);

        Assert.Equal(UpdateResult.Saved, await _database.Repository.UpdateAsync("one", new TaskList("Trip 2"), version: 1, Token));
        Assert.Equal(2, (await SingleAsync(_database.Repository)).Version);

        Assert.Equal(UpdateResult.Saved, await _database.Repository.UpdateAsync("one", new TaskList("Trip 3"), version: 2, Token));
        Assert.Equal(3, (await SingleAsync(_database.Repository)).Version);
    }

    [Fact]
    public async Task ASaveOfAnOldVersion_IsRefused_AndLeavesTheOtherWritersList()
    {
        TaskList list = TestLists.Sample(new SequentialIdGenerator());
        await _database.Repository.InsertAsync("one", ListKind.List, list, Token);
        list.Name = "First";
        await _database.Reopen().UpdateAsync("one", list, version: 1, Token);

        Assert.Equal(UpdateResult.Changed, await _database.Repository.UpdateAsync("one", new TaskList("Second"), version: 1, Token));

        StoredList stored = await SingleAsync(_database.Repository);
        Assert.Equal(2, stored.Version);
        Assert.Equal(ListJsonSerializer.Serialize(list), ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task TwoSavesOfOneVersion_NeverBothPass()
    {
        await _database.Repository.InsertAsync("one", ListKind.List, new TaskList("Trip"), Token);

        UpdateResult[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(
            index => _database.Reopen().UpdateAsync("one", new TaskList($"Writer {index}"), version: 1, Token)));

        Assert.Single(results, result => result == UpdateResult.Saved);
        Assert.Equal(7, results.Count(result => result == UpdateResult.Changed));
        Assert.Equal(2, (await SingleAsync(_database.Repository)).Version);
    }

    [Fact]
    public async Task ALocalList_IsPrivate()
    {
        await _database.Repository.InsertAsync("one", ListKind.List, new TaskList("Trip"), Token);

        ListSharing sharing = (await SingleAsync(_database.Repository)).Sharing;
        Assert.True(sharing.IsOwner);
        Assert.False(sharing.IsShared);
        Assert.Equal(Profiles.Local, sharing.OwnerName);
    }

    [Fact]
    public async Task Sharing_HasFiveOutcomes()
    {
        SqlListRepository anna = _database.OpenAs("Anna");
        SqlListRepository bob = _database.OpenAs("Bob");
        await anna.InsertAsync("one", ListKind.List, new TaskList("Groceries"), Token);

        Assert.Equal(new ShareResult(ShareOutcome.UnknownUser, null), await anna.ShareAsync("one", "Bob", Token));

        await bob.GetAllAsync(ListKind.List, Token);

        ShareResult shared = await anna.ShareAsync("one", " bob ", Token);
        Assert.Equal(ShareOutcome.Shared, shared.Outcome);
        Assert.True(shared.Sharing!.IsOwner);
        Assert.Equal("Anna", shared.Sharing.OwnerName);
        Assert.Equal(["Bob"], shared.Sharing.Members);

        ShareResult again = await anna.ShareAsync("one", "Bob", Token);
        Assert.Equal(ShareOutcome.AlreadyShared, again.Outcome);
        Assert.Equal(["Bob"], again.Sharing!.Members);

        Assert.Equal(new ShareResult(ShareOutcome.Self, null), await anna.ShareAsync("one", "ANNA", Token));
        Assert.Equal(new ShareResult(ShareOutcome.NotOwner, null), await bob.ShareAsync("one", "Anna", Token));
        Assert.Equal(new ShareResult(ShareOutcome.NotOwner, null), await anna.ShareAsync("none", "Bob", Token));
    }

    [Fact]
    public async Task AMember_ReadsAndSavesTheList_AndTheOwnerReadsTheirChange()
    {
        (SqlListRepository anna, SqlListRepository bob) = await SharedAsync();

        StoredList seen = await SingleAsync(bob);
        Assert.False(seen.Sharing.IsOwner);
        Assert.Equal("Anna", seen.Sharing.OwnerName);
        Assert.Equal(["Bob"], seen.Sharing.Members);

        seen.List.Categories.Clear();
        seen.List.Name = "Bob was here";
        Assert.Equal(UpdateResult.Saved, await bob.UpdateAsync("one", seen.List, seen.Version, Token));

        StoredList stored = await SingleAsync(anna);
        Assert.Equal("Bob was here", stored.List.Name);
        Assert.Empty(stored.List.Categories);
        Assert.True(stored.Sharing.IsOwner);
    }

    [Fact]
    public async Task AMembersDelete_OnlyLeavesTheList()
    {
        (SqlListRepository anna, SqlListRepository bob) = await SharedAsync();

        Assert.True(await bob.DeleteAsync("one", Token));
        Assert.False(await bob.DeleteAsync("one", Token));

        Assert.Empty(await bob.GetAllAsync(ListKind.List, Token));
        StoredList left = await SingleAsync(anna);
        Assert.False(left.Sharing.IsShared);
        Assert.Equal(3, left.List.Categories.Sum(category => category.Items.Count));
    }

    [Fact]
    public async Task TheOwnersDelete_RemovesTheListForEverybody()
    {
        (SqlListRepository anna, SqlListRepository bob) = await SharedAsync();

        Assert.True(await anna.DeleteAsync("one", Token));

        Assert.Empty(await bob.GetAllAsync(ListKind.List, Token));
        Assert.Equal(UpdateResult.Gone, await bob.UpdateAsync("one", new TaskList("Back"), version: 1, Token));
        Assert.Equal(0L, Scalar("SELECT COUNT(*) FROM list_members;"));
    }

    [Fact]
    public async Task StopSharing_TakesTheListBack()
    {
        (SqlListRepository anna, SqlListRepository bob) = await SharedAsync();

        Assert.False(await bob.StopSharingAsync("one", Token));
        Assert.Single(await bob.GetAllAsync(ListKind.List, Token));

        Assert.True(await anna.StopSharingAsync("one", Token));

        Assert.Empty(await bob.GetAllAsync(ListKind.List, Token));
        Assert.Equal(UpdateResult.Gone, await bob.UpdateAsync("one", new TaskList("Mine"), version: 1, Token));
        Assert.Empty((await SingleAsync(anna)).Sharing.Members);
        Assert.True(await anna.StopSharingAsync("one", Token));
    }

    [Fact]
    public async Task Members_AreInTheOrderOfTheirNames()
    {
        SqlListRepository anna = _database.OpenAs("Anna");
        await anna.InsertAsync("one", ListKind.List, new TaskList("Groceries"), Token);

        foreach (string name in new[] { "zoe", "Bob", "chris" })
        {
            await _database.OpenAs(name).GetAllAsync(ListKind.List, Token);
            await anna.ShareAsync("one", name, Token);
        }

        Assert.Equal(["Bob", "chris", "zoe"], (await SingleAsync(anna)).Sharing.Members);
        Assert.Equal(["Bob", "chris", "zoe"], (await SingleAsync(_database.OpenAs("Zoe"))).Sharing.Members);
    }

    [Fact]
    public async Task ADatabaseFromANewerVersion_IsRefused_AndLeftAlone()
    {
        await _database.Repository.InsertAsync("one", ListKind.List, new TaskList("Trip"), Token);
        Scalar("PRAGMA user_version = 99;");
        byte[] before = await File.ReadAllBytesAsync(_database.File, Token);

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => _database.Reopen().GetAllAsync(ListKind.List, Token));

        Assert.Contains("newer version", refusal.Message, StringComparison.Ordinal);
        Assert.Equal(before, await File.ReadAllBytesAsync(_database.File, Token));
    }

    /// <summary>
    /// SQLite's own words are English, and for a developer.
    /// </summary>
    [Fact]
    public async Task ADatabaseThatCannotBeOpened_IsExplained()
    {
        Directory.CreateDirectory(_database.File);

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => _database.Repository.GetAllAsync(ListKind.List, Token));

        Assert.Equal($"The database \"{_database.File}\" could not be used: The file could not be read or written.", refusal.Message);
    }

    [Fact]
    public async Task AFileThatIsNotADatabase_IsRefused_AndLeftAlone()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_database.File)!);
        string text = string.Join('\n', Enumerable.Repeat("Not a database at all.", 100));
        await File.WriteAllTextAsync(_database.File, text, Token);

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => _database.Repository.GetAllAsync(ListKind.List, Token));

        Assert.Contains("not a database", refusal.Message, StringComparison.Ordinal);
        Assert.Equal(text, await File.ReadAllTextAsync(_database.File, Token));
    }

    private static async Task<StoredList> SingleAsync(SqlListRepository repository)
        => Assert.Single(await repository.GetAllAsync(ListKind.List, Token));

    /// <summary>
    /// Anna's list "one", shared with Bob.
    /// </summary>
    private async Task<(SqlListRepository Anna, SqlListRepository Bob)> SharedAsync()
    {
        SqlListRepository anna = _database.OpenAs("Anna");
        SqlListRepository bob = _database.OpenAs("Bob");
        await bob.GetAllAsync(ListKind.List, Token);
        await anna.InsertAsync("one", ListKind.List, TestLists.Sample(new SequentialIdGenerator()), Token);
        Assert.Equal(ShareOutcome.Shared, (await anna.ShareAsync("one", "Bob", Token)).Outcome);

        return (anna, bob);
    }

    private object? Scalar(string sql)
    {
        using SqliteConnection connection = new($"Data Source={_database.File};Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar();
    }
}
