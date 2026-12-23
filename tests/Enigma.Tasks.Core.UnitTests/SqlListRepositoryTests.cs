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

        Assert.True(await _database.Repository.UpdateAsync("one", list, Token));

        StoredList stored = Assert.Single(await _database.Reopen().GetAllAsync(ListKind.List, Token));
        Assert.Equal(ListJsonSerializer.Serialize(list), ListJsonSerializer.Serialize(stored.List));
    }

    [Fact]
    public async Task Update_OfADeletedList_DoesNotBringItBack()
    {
        TaskList list = TestLists.Sample(new SequentialIdGenerator());
        await _database.Repository.InsertAsync("one", ListKind.List, list, Token);

        Assert.True(await _database.Repository.DeleteAsync("one", Token));
        Assert.False(await _database.Repository.UpdateAsync("one", list, Token));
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

        await Assert.ThrowsAsync<ListStorageException>(() => _database.Repository.UpdateAsync("one", list, Token));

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
        Assert.All(all, stored => Assert.Equal(2, stored.List.Categories.Count));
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

        Assert.False(await _database.OpenAs("Bob").UpdateAsync("one", new TaskList("Mine now"), Token));
        Assert.False(await _database.OpenAs("Bob").DeleteAsync("one", Token));

        StoredList stored = Assert.Single(await _database.OpenAs("Anna").GetAllAsync(ListKind.List, Token));
        Assert.Equal(before, ListJsonSerializer.Serialize(stored.List));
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

    private object? Scalar(string sql)
    {
        using SqliteConnection connection = new($"Data Source={_database.File};Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar();
    }
}
