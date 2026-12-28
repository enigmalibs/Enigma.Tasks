using System;
using System.Linq;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Comparing two lists, member by member.
/// </summary>
public sealed class TaskListTests
{
    /// <summary>
    /// Gets a name for each way two lists can differ, and what makes them.
    /// </summary>
    public static TheoryData<string, Action<TaskList>> Differences => new()
    {
        { "the list's name", list => list.Name += " " },
        { "a category's identifier", list => list.Categories[^1].Id += "x" },
        { "a category's name", list => list.Categories[^1].Name = list.Categories[^1].Name.ToUpperInvariant() },
        { "a category less", list => list.Categories.RemoveAt(list.Categories.Count - 1) },
        { "a category more", list => list.Categories.Add(new TaskCategory("c-new", "New")) },
        { "the order of the categories", list => list.Categories.Reverse() },
        { "an item's identifier", list => list.Categories[^1].Items[^1].Id += "x" },
        { "an item's text", list => list.Categories[^1].Items[^1].Text += "." },
        { "an item's tick", list => list.Categories[^1].Items[^1].Done ^= true },
        { "an item less", list => list.Categories[^1].Items.RemoveAt(0) },
        { "an item more", list => list.Categories[^1].Items.Add(new TaskItem("i-new", "New")) },
        { "the order of the items", list => list.Categories[^1].Items.Reverse() },
    };

    [Theory]
    [MemberData(nameof(Differences), DisableDiscoveryEnumeration = true)]
    public void ADifferenceInAnyMember_IsFound(string what, Action<TaskList> change)
    {
        TaskList list = Judith();
        TaskList other = list.Snapshot();
        Assert.True(list.HasSameContentAs(other));

        change(other);

        Assert.False(list.HasSameContentAs(other), what);
        Assert.False(other.HasSameContentAs(list), what);
    }

    [Fact]
    public void EmptyLists_AreTheSame() => Assert.True(new TaskList("A").HasSameContentAs(new TaskList("A")));

    [Fact]
    public void ComparingTwoLists_BuildsNothing()
    {
        TaskList list = Judith();
        TaskList other = list.Snapshot();

        // Once before measuring, for what the runtime itself does the first time.
        Assert.True(list.HasSameContentAs(other));

        long before = GC.GetAllocatedBytesForCurrentThread();
        bool same = list.HasSameContentAs(other);
        long built = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(same);
        Assert.Equal(0, built);
        Assert.Equal(94, list.Categories.Sum(category => category.Items.Count));
    }

    private static TaskList Judith() => new ListJsonSerializer(new SequentialIdGenerator()).Deserialize(TestLists.ReadJudithJson());
}
