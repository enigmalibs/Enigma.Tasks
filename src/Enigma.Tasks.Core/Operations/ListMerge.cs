using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Operations;

/// <summary>
/// Makes one list of two that were changed apart, from the list they both started as.
/// </summary>
/// <remarks>
/// <para>
/// It goes by identity, field by field: what only one side changed is taken from that side. Where both changed the same
/// field, <c>mine</c> wins, whichever came first: nobody can tell.
/// </para>
/// <para>
/// A change wins over a deletion, so that nothing anybody wrote or ticked is lost: what was deleted needlessly is
/// deleted again in a second, what is gone has to be remembered.
/// </para>
/// </remarks>
public static class ListMerge
{
    /// <summary>
    /// Merges two versions of a list.
    /// </summary>
    /// <param name="origin">
    /// What both started from. An empty list when that is not known: nothing is then taken for deleted.
    /// </param>
    /// <param name="mine">One version, which wins where both changed the same thing.</param>
    /// <param name="theirs">The other one.</param>
    /// <returns>A new list; the three others are left as they are, and share nothing with it.</returns>
    public static TaskList Merge(TaskList origin, TaskList mine, TaskList theirs)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(mine);
        ArgumentNullException.ThrowIfNull(theirs);

        Version before = new(origin);
        Version left = new(mine);
        Version right = new(theirs);

        Dictionary<string, Placed> items = MergeItems(before, left, right);
        ILookup<string, string> contents = items
            .ToLookup(pair => pair.Value.Category, pair => pair.Key, StringComparer.Ordinal);
        Dictionary<string, string> names = MergeCategories(before, left, right, contents);

        return new TaskList(
            Pick(origin.Name, mine.Name, theirs.Name),
            Order(before.CategoryIds, left.CategoryIds, right.CategoryIds, names.ContainsKey)
                .Select(id => new TaskCategory(
                    id,
                    names[id],
                    Order(before.ItemIds(id), left.ItemIds(id), right.ItemIds(id), contents[id].Contains)
                        .Select(item => new TaskItem(item, items[item].Text, items[item].Done)))));
    }

    /// <summary>
    /// Takes the value of the side that changed it.
    /// </summary>
    private static T Pick<T>(T origin, T mine, T theirs)
        => EqualityComparer<T>.Default.Equals(origin, mine) ? theirs : mine;

    private static Dictionary<string, Placed> MergeItems(Version origin, Version mine, Version theirs)
    {
        Dictionary<string, Placed> merged = new(StringComparer.Ordinal);

        foreach (string id in mine.Items.Keys.Union(theirs.Items.Keys, StringComparer.Ordinal))
        {
            Placed? before = origin.Items.GetValueOrDefault(id);
            Placed? left = mine.Items.GetValueOrDefault(id);
            Placed? right = theirs.Items.GetValueOrDefault(id);

            if (left is not null && right is not null)
            {
                merged[id] = before is null
                    ? left
                    : new Placed(
                        Pick(before.Category, left.Category, right.Category),
                        Pick(before.Text, left.Text, right.Text),
                        Pick(before.Done, left.Done, right.Done));
            }
            else if ((left ?? right) is { } only && only != before)
            {
                // Added on that side, or changed there and deleted on the other. The same as before is a deletion.
                merged[id] = only;
            }
        }

        return merged;
    }

    /// <returns>The names of the categories that stay, by identity.</returns>
    private static Dictionary<string, string> MergeCategories(
        Version origin,
        Version mine,
        Version theirs,
        ILookup<string, string> contents)
    {
        Dictionary<string, string> merged = new(StringComparer.Ordinal);

        foreach (string id in mine.CategoryIds.Union(theirs.CategoryIds, StringComparer.Ordinal))
        {
            string? before = origin.Categories.GetValueOrDefault(id);
            string? left = mine.Categories.GetValueOrDefault(id);
            string? right = theirs.Categories.GetValueOrDefault(id);

            if (left is not null && right is not null)
            {
                merged[id] = before is null ? left : Pick(before, left, right);
            }
            else if ((left ?? right) is { } only && (only != before || contents.Contains(id)))
            {
                merged[id] = only;
            }
        }

        return merged;
    }

    /// <summary>
    /// Puts what stays in order: theirs, or mine when something was moved there.
    /// </summary>
    /// <param name="origin">The identities as they were.</param>
    /// <param name="mine">Those of one side.</param>
    /// <param name="theirs">Those of the other one.</param>
    /// <param name="stays">Says which are in the result, and in this place of it.</param>
    /// <returns>Each one that stays, once.</returns>
    private static List<string> Order(
        IReadOnlyList<string> origin,
        IReadOnlyList<string> mine,
        IReadOnlyList<string> theirs,
        Func<string, bool> stays)
    {
        (IReadOnlyList<string> first, IReadOnlyList<string> second) =
            IsMoved(origin, mine) ? (mine, theirs) : (theirs, mine);
        List<string> ordered = [.. first.Where(stays).Distinct(StringComparer.Ordinal)];
        int after = -1;

        // What only the other side has goes after what it followed there.
        foreach (string id in second.Where(stays))
        {
            int place = ordered.IndexOf(id);

            if (place < 0)
            {
                place = after + 1;
                ordered.Insert(place, id);
            }

            after = place;
        }

        return ordered;
    }

    /// <summary>
    /// Says whether what both have is in another order.
    /// </summary>
    private static bool IsMoved(IReadOnlyList<string> origin, IReadOnlyList<string> now)
        => !origin.Intersect(now, StringComparer.Ordinal)
            .SequenceEqual(now.Intersect(origin, StringComparer.Ordinal), StringComparer.Ordinal);

    /// <summary>
    /// An item, and the category it is in.
    /// </summary>
    private sealed record Placed(string Category, string Text, bool Done);

    /// <summary>
    /// A list, by identity.
    /// </summary>
    private sealed class Version
    {
        private readonly Dictionary<string, IReadOnlyList<string>> _contents = new(StringComparer.Ordinal);

        public Version(TaskList list)
        {
            CategoryIds = [.. list.Categories.Select(category => category.Id)];

            foreach (TaskCategory category in list.Categories)
            {
                Categories[category.Id] = category.Name;
                _contents[category.Id] = [.. category.Items.Select(item => item.Id)];

                foreach (TaskItem item in category.Items)
                {
                    Items[item.Id] = new Placed(category.Id, item.Text, item.Done);
                }
            }
        }

        public IReadOnlyList<string> CategoryIds { get; }

        public Dictionary<string, string> Categories { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, Placed> Items { get; } = new(StringComparer.Ordinal);

        public IReadOnlyList<string> ItemIds(string category) => _contents.GetValueOrDefault(category) ?? [];
    }
}
