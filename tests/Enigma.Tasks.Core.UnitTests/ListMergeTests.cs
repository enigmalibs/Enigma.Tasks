using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Two people changed the same list apart: what each of them did has to be in what comes out.
/// </summary>
public sealed class ListMergeTests
{
    private const string Origin = "Groceries | Fruit: apples, pears | Dairy: milk, butter";

    /// <summary>
    /// What one side did, what the other did, and what they get. The sides are swapped too, so every rule holds both
    /// ways.
    /// </summary>
    [Theory]

    // One side only.
    [InlineData("nothing at all", Origin, Origin, Origin)]
    [InlineData(
        "a tick",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter",
        Origin,
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter")]
    [InlineData(
        "a new name",
        "Party | Fruit: apples, pears | Dairy: milk, butter",
        Origin,
        "Party | Fruit: apples, pears | Dairy: milk, butter")]
    [InlineData(
        "a deleted item",
        "Groceries | Fruit: apples | Dairy: milk, butter",
        Origin,
        "Groceries | Fruit: apples | Dairy: milk, butter")]
    [InlineData("a deleted category", "Groceries | Dairy: milk, butter", Origin, "Groceries | Dairy: milk, butter")]
    [InlineData(
        "an empty new category",
        "Groceries | Fruit: apples, pears | Dairy: milk, butter | Bread:",
        Origin,
        "Groceries | Fruit: apples, pears | Dairy: milk, butter | Bread:")]
    [InlineData(
        "another order",
        "Groceries | Dairy: butter, milk | Fruit: apples, pears",
        Origin,
        "Groceries | Dairy: butter, milk | Fruit: apples, pears")]
    [InlineData(
        "an item moved to another category",
        "Groceries | Fruit: pears | Dairy: milk, apples, butter",
        Origin,
        "Groceries | Fruit: pears | Dairy: milk, apples, butter")]

    // Both.
    [InlineData(
        "ticks in the shop, milk added at home",
        "Groceries | Fruit: apples*, pears* | Dairy: milk, butter*",
        "Groceries | Fruit: apples, pears | Dairy: milk, butter, cream",
        "Groceries | Fruit: apples*, pears* | Dairy: milk, butter*, cream")]
    [InlineData(
        "the same tick",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter")]
    [InlineData(
        "an item ticked here and deleted there stays",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter",
        "Groceries | Fruit: pears | Dairy: milk, butter",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter")]
    [InlineData(
        "a category deleted there keeps the item that was ticked here",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter",
        "Groceries | Dairy: milk, butter",
        "Groceries | Fruit: apples* | Dairy: milk, butter")]
    [InlineData(
        "a category deleted there keeps the item that was added here",
        "Groceries | Fruit: apples, pears, plums | Dairy: milk, butter",
        "Groceries | Dairy: milk, butter",
        "Groceries | Fruit: plums | Dairy: milk, butter")]
    [InlineData(
        "an item moved here and ticked there",
        "Groceries | Fruit: pears | Dairy: milk, butter, apples",
        "Groceries | Fruit: apples*, pears | Dairy: milk, butter",
        "Groceries | Fruit: pears | Dairy: milk, butter, apples*")]
    [InlineData(
        "an order here and an item there",
        "Groceries | Dairy: milk, butter | Fruit: pears, apples",
        "Groceries | Fruit: apples, plums, pears | Dairy: milk, butter",
        "Groceries | Dairy: milk, butter | Fruit: pears, apples, plums")]
    [InlineData(
        "a category added on each side",
        "Groceries | Fruit: apples, pears | Bread: rolls | Dairy: milk, butter",
        "Groceries | Fruit: apples, pears | Dairy: milk, butter | Fish: cod",
        "Groceries | Fruit: apples, pears | Bread: rolls | Dairy: milk, butter | Fish: cod")]
    public void WhatEitherSideDid_IsInTheResult(string what, string one, string other, string expected)
    {
        Assert.Equal((what, expected), (what, Write(ListMerge.Merge(Read(Origin), Read(one), Read(other)))));
        Assert.Equal((what, expected), (what, Write(ListMerge.Merge(Read(Origin), Read(other), Read(one)))));
    }

    [Fact]
    public void WhereBothChangedTheSame_MineWins()
    {
        TaskList origin = Named("List", "Fruit", "apples", done: false);
        TaskList mine = Named("My list", "My fruit", "my apples", done: true);
        TaskList theirs = Named("Their list", "Their fruit", "their apples", done: false);

        AssertSame(mine, ListMerge.Merge(origin, mine, theirs));
        AssertSame(
            Named("Their list", "Their fruit", "their apples", done: true),
            ListMerge.Merge(origin, theirs, mine));
    }

    /// <summary>
    /// Each field by itself: a new text on one side and a tick on the other are both kept.
    /// </summary>
    [Fact]
    public void AnItemRewordedHereAndTickedThere_IsBoth()
        => AssertSame(
            Named("List", "Fresh fruit", "red apples", done: true),
            ListMerge.Merge(
                Named("List", "Fruit", "apples", done: false),
                Named("List", "Fruit", "red apples", done: false),
                Named("List", "Fresh fruit", "apples", done: true)));

    /// <summary>
    /// An answer that was lost: the server may have a first version of a list this device believes it never sent.
    /// </summary>
    [Fact]
    public void WithoutAnOrigin_NothingIsTakenForDeleted()
        => Assert.Equal(
            "Groceries | Fruit: apples*, plums, pears",
            Write(ListMerge.Merge(
                new TaskList(string.Empty),
                Read("Groceries | Fruit: apples*, plums"),
                Read("Groceries | Fruit: apples, pears"))));

    [Fact]
    public void WhatWasMerged_MergesWithEitherSideIntoItself()
    {
        TaskList origin = Read(Origin);
        TaskList mine = Read("Groceries | Fruit: pears, apples* | Dairy: butter | Bread: rolls");
        TaskList theirs = Read("Party | Dairy: milk*, butter, cream | Fruit: apples");

        TaskList merged = ListMerge.Merge(origin, mine, theirs);

        AssertSame(merged, ListMerge.Merge(theirs, theirs, merged));
        AssertSame(merged, ListMerge.Merge(mine, merged, mine));
        AssertSame(merged, ListMerge.Merge(origin, merged, merged));
    }

    [Fact]
    public void TheListsThatAreMerged_StayAsTheyAre_AndShareNothingWithTheResult()
    {
        TaskList origin = Read(Origin);
        TaskList mine = Read("Groceries | Fruit: apples*, pears | Dairy: milk, butter");
        TaskList theirs = Read("Groceries | Fruit: apples, pears | Dairy: milk, butter, cream");

        TaskList merged = ListMerge.Merge(origin, mine, theirs);
        merged.Name = "Changed";

        foreach (TaskCategory category in merged.Categories)
        {
            category.Name = "Changed";
            category.Items.ForEach(item => item.Text = "Changed");
            category.Items.Clear();
        }

        Assert.Equal(Origin, Write(origin));
        Assert.Equal("Groceries | Fruit: apples*, pears | Dairy: milk, butter", Write(mine));
        Assert.Equal("Groceries | Fruit: apples, pears | Dairy: milk, butter, cream", Write(theirs));
    }

    /// <summary>
    /// Whatever two people do to a list, the result can be stored: each identity once, and every item in a category.
    /// </summary>
    [Fact]
    public void WhateverWasDone_EachIdentityIsThereOnce_AndNoTickIsLost()
    {
        Random random = new(8413);

        for (int round = 0; round < 500; round++)
        {
            TaskList origin = Read("L | a: 1, 2, 3 | b: 4, 5, 6 | c: 7, 8");
            TaskList mine = Shuffle(origin, random, "m");
            TaskList theirs = Shuffle(origin, random, "t");

            TaskList merged = ListMerge.Merge(origin, mine, theirs);

            string[] items = [.. Items(merged).Select(item => item.Id)];
            Assert.Equal(items.Distinct(), items);
            string[] categories = [.. merged.Categories.Select(category => category.Id)];
            Assert.Equal(categories.Distinct(), categories);
            Assert.Subset(
                Items(merged).Where(item => item.Done).Select(item => item.Id).ToHashSet(),
                Items(mine).Concat(Items(theirs)).Where(item => item.Done).Select(item => item.Id).ToHashSet());
        }
    }

    private static IEnumerable<TaskItem> Items(TaskList list) => list.Categories.SelectMany(category => category.Items);

    /// <summary>
    /// Does a few things to a copy of a list: ticks, deletes, adds and moves, items and categories.
    /// </summary>
    private static TaskList Shuffle(TaskList origin, Random random, string side)
    {
        TaskList list = origin.Snapshot();

        for (int step = 0; step < 6 && list.Categories.Count > 0; step++)
        {
            TaskCategory category = list.Categories[random.Next(list.Categories.Count)];
            TaskItem? item = category.Items.Count == 0 ? null : category.Items[random.Next(category.Items.Count)];

            switch (random.Next(6))
            {
                case 0 when item is not null:
                    item.Done = true;
                    break;

                case 1 when item is { Done: false }:
                    category.Items.Remove(item);
                    break;

                case 2:
                    category.Items.Insert(random.Next(category.Items.Count + 1), new TaskItem($"{side}{step}", "new"));
                    break;

                case 3 when item is not null:
                    category.Items.Remove(item);
                    TaskCategory other = list.Categories[random.Next(list.Categories.Count)];
                    other.Items.Insert(random.Next(other.Items.Count + 1), item);
                    break;

                case 4 when !category.Items.Exists(known => known.Done):
                    list.Categories.Remove(category);
                    break;

                case 5:
                    list.Categories.Remove(category);
                    list.Categories.Insert(random.Next(list.Categories.Count + 1), category);
                    break;
            }
        }

        return list;
    }

    private static TaskList Named(string name, string category, string item, bool done)
        => new(name, [new TaskCategory("c", category, [new TaskItem("i", item, done)])]);

    /// <summary>
    /// Reads "Name | Category: item, ticked item* | …". What is called the same is the same.
    /// </summary>
    private static TaskList Read(string text)
    {
        string[] parts = text.Split(" | ");

        return new TaskList(parts[0], parts.Skip(1).Select(part =>
        {
            string[] category = part.Split(':', StringSplitOptions.TrimEntries);

            return new TaskCategory(category[0], category[0], category[1]
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(item => new TaskItem(item.TrimEnd('*'), item.TrimEnd('*'), item.EndsWith('*'))));
        }));
    }

    private static string Write(TaskList list)
        => string.Join(" | ", list.Categories
            .Select(category => $"{category.Name}: {string.Join(", ", category.Items.Select(Write))}".TrimEnd())
            .Prepend(list.Name));

    private static string Write(TaskItem item) => item.Done ? item.Text + "*" : item.Text;

    private static void AssertSame(TaskList expected, TaskList actual)
        => Assert.True(expected.HasSameContentAs(actual), $"{Write(expected)}{Environment.NewLine}{Write(actual)}");
}
