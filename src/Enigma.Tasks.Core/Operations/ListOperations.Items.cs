using System;
using System.Collections.Generic;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Operations;

// What is done to an item.
public sealed partial class ListOperations
{
    /* ------------------------------------------------------------------- lookups */

    /// <summary>
    /// Finds an item anywhere in the list, together with where it sits.
    /// </summary>
    /// <param name="list">The list to look in.</param>
    /// <param name="itemId">The identifier to look for.</param>
    /// <returns>Where the item is, or <see langword="null"/> when the list has no such item.</returns>
    public static ItemLocation? Locate(TaskList list, string? itemId)
    {
        ArgumentNullException.ThrowIfNull(list);

        if (string.IsNullOrEmpty(itemId))
        {
            return null;
        }

        for (int c = 0; c < list.Categories.Count; c++)
        {
            List<TaskItem> items = list.Categories[c].Items;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id == itemId)
                {
                    return new ItemLocation(list.Categories[c], c, items[i], i);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds an item by identifier.
    /// </summary>
    /// <param name="list">The list to look in.</param>
    /// <param name="itemId">The identifier to look for.</param>
    /// <returns>The item, or <see langword="null"/> when the list has no such item.</returns>
    public static TaskItem? FindItem(TaskList list, string? itemId) => Locate(list, itemId)?.Item;

    /* ----------------------------------------------------------------- mutations */

    /// <summary>
    /// Adds an item to a category.
    /// </summary>
    /// <param name="list">The list it belongs to.</param>
    /// <param name="categoryId">Which category.</param>
    /// <param name="text">The item's label; a blank one is refused.</param>
    /// <param name="atIndex">Where to put it; <see langword="null"/> appends.</param>
    /// <returns>The created item, or <see langword="null"/> when nothing was added.</returns>
    public TaskItem? AddItem(TaskList list, string? categoryId, string? text, int? atIndex = null)
    {
        TaskCategory? category = FindCategory(list, categoryId);

        if (category is null || IsBlank(text))
        {
            return null;
        }

        TaskItem item = CreateItem(text);
        category.Items.Insert(Clamp(atIndex, category.Items.Count), item);

        return item;
    }

    /// <summary>
    /// Renames an item.
    /// </summary>
    /// <param name="list">The list it belongs to.</param>
    /// <param name="itemId">Which item.</param>
    /// <param name="text">The new label; a blank one is refused.</param>
    /// <returns>The previous label, or <see langword="null"/> when nothing changed.</returns>
    public static string? RenameItem(TaskList list, string? itemId, string? text)
    {
        TaskItem? item = FindItem(list, itemId);

        if (item is null || IsBlank(text))
        {
            return null;
        }

        string previous = item.Text;
        item.Text = text.Trim();

        return previous == item.Text ? null : previous;
    }

    /// <summary>
    /// Removes an item.
    /// </summary>
    /// <param name="list">The list it belongs to.</param>
    /// <param name="itemId">Which item.</param>
    /// <returns>What to hand <see cref="Restore"/> to put it back, or <see langword="null"/>.</returns>
    public static ListRemoval? RemoveItem(TaskList list, string? itemId)
    {
        ItemLocation? found = Locate(list, itemId);

        if (found is null)
        {
            return null;
        }

        found.Category.Items.RemoveAt(found.Index);

        return new ItemRemoval(found.Category.Id, found.Index, found.Item);
    }

    /// <summary>
    /// Ticks or unticks one item.
    /// </summary>
    /// <param name="list">The list it belongs to.</param>
    /// <param name="itemId">Which item.</param>
    /// <param name="value">The state to set; <see langword="null"/> flips it.</param>
    /// <returns>The new state, or <see langword="null"/> when the item is unknown.</returns>
    public static bool? Toggle(TaskList list, string? itemId, bool? value = null)
    {
        TaskItem? item = FindItem(list, itemId);

        if (item is null)
        {
            return null;
        }

        item.Done = value ?? !item.Done;

        return item.Done;
    }

    /// <summary>
    /// Ticks or unticks every item of the list, or of one category.
    /// </summary>
    /// <param name="list">The list to change.</param>
    /// <param name="done">The state to set.</param>
    /// <param name="categoryId">One category, or <see langword="null"/> for the whole list.</param>
    /// <returns>How many items actually changed.</returns>
    public static int SetAllDone(TaskList list, bool done, string? categoryId = null)
    {
        ArgumentNullException.ThrowIfNull(list);

        IEnumerable<TaskCategory> categories = categoryId is null
            ? list.Categories
            : FindCategory(list, categoryId) is { } one ? [one] : [];

        int changed = 0;

        foreach (TaskCategory category in categories)
        {
            foreach (TaskItem item in category.Items)
            {
                if (item.Done != done)
                {
                    item.Done = done;
                    changed++;
                }
            }
        }

        return changed;
    }

    /* ---------------------------------------------------------------- reordering */

    /// <summary>
    /// Moves an item, possibly into another category.
    /// </summary>
    /// <param name="list">The list to reorder.</param>
    /// <param name="itemId">Which item.</param>
    /// <param name="toCategoryId">The category it should end up in.</param>
    /// <param name="toIndex">
    /// The wanted position in the target category <em>after</em> the item has been taken out of
    /// its current one.
    /// </param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    public static bool MoveItem(TaskList list, string? itemId, string? toCategoryId, int toIndex)
    {
        ItemLocation? found = Locate(list, itemId);

        if (found is null)
        {
            return false;
        }

        TaskCategory? target = FindCategory(list, toCategoryId);

        if (target is null)
        {
            return false;
        }

        bool sameCategory = ReferenceEquals(target, found.Category);
        int wanted = Clamp(toIndex, sameCategory ? found.Category.Items.Count - 1 : target.Items.Count);

        if (sameCategory && wanted == found.Index)
        {
            return false;
        }

        found.Category.Items.RemoveAt(found.Index);
        target.Items.Insert(Clamp(wanted, target.Items.Count), found.Item);

        return true;
    }

    /// <summary>
    /// Moves an item up or down by one position.
    /// </summary>
    /// <param name="list">The list to reorder.</param>
    /// <param name="itemId">Which item.</param>
    /// <param name="delta">-1 to move it up, 1 to move it down.</param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    /// <remarks>
    /// At the top or the bottom of a category the item hops into the neighbouring one, so the
    /// two buttons alone can move an item anywhere in the list — which is what makes reordering
    /// work without a pointer.
    /// </remarks>
    public static bool MoveItemBy(TaskList list, string? itemId, int delta)
    {
        ItemLocation? found = Locate(list, itemId);

        if (found is null || (delta != 1 && delta != -1))
        {
            return false;
        }

        int next = found.Index + delta;

        if (next >= 0 && next < found.Category.Items.Count)
        {
            return MoveItem(list, itemId, found.Category.Id, next);
        }

        int neighbourIndex = found.CategoryIndex + delta;

        if (neighbourIndex < 0 || neighbourIndex >= list.Categories.Count)
        {
            return false;
        }

        TaskCategory neighbour = list.Categories[neighbourIndex];

        return MoveItem(list, itemId, neighbour.Id, delta == -1 ? neighbour.Items.Count : 0);
    }

    /// <summary>
    /// Moves an item onto a drop slot.
    /// </summary>
    /// <param name="list">The list to reorder.</param>
    /// <param name="itemId">Which item.</param>
    /// <param name="toCategoryId">The category dropped into.</param>
    /// <param name="slotIndex">The slot, counted in the layout as it looks before the item leaves.</param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    /// <remarks>
    /// A slot index is what a drag gesture measures on screen — the gaps between the rows as
    /// they are drawn, with the dragged row still among them. Dropping below your own position
    /// therefore has to account for the gap you are about to leave behind.
    /// </remarks>
    public static bool MoveItemToSlot(TaskList list, string? itemId, string? toCategoryId, int slotIndex)
    {
        ItemLocation? found = Locate(list, itemId);

        if (found is null)
        {
            return false;
        }

        int target = slotIndex;

        if (found.Category.Id == toCategoryId)
        {
            if (target > found.Index)
            {
                target--;
            }

            if (target == found.Index)
            {
                return false;
            }
        }

        return MoveItem(list, itemId, toCategoryId, target);
    }
}
