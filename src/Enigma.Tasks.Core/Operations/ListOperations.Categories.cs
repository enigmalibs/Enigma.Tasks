using System;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Operations;

// What is done to a category.
public sealed partial class ListOperations
{
    /* ------------------------------------------------------------------- lookups */

    /// <summary>
    /// Finds a category by identifier.
    /// </summary>
    /// <param name="list">The list to look in.</param>
    /// <param name="categoryId">The identifier to look for.</param>
    /// <returns>The category, or <see langword="null"/> when the list has no such category.</returns>
    public static TaskCategory? FindCategory(TaskList list, string? categoryId)
    {
        ArgumentNullException.ThrowIfNull(list);

        int index = IndexOfCategory(list, categoryId);

        return index < 0 ? null : list.Categories[index];
    }

    /* ----------------------------------------------------------------- mutations */

    /// <summary>
    /// Adds a category.
    /// </summary>
    /// <param name="list">The list to add to.</param>
    /// <param name="name">The category name; blank falls back to the default.</param>
    /// <param name="atIndex">Where to put it; <see langword="null"/> appends.</param>
    /// <returns>The created category.</returns>
    public TaskCategory AddCategory(TaskList list, string? name = null, int? atIndex = null)
    {
        ArgumentNullException.ThrowIfNull(list);

        TaskCategory category = CreateCategory(name);
        list.Categories.Insert(Clamp(atIndex, list.Categories.Count), category);

        return category;
    }

    /// <summary>
    /// Renames a category.
    /// </summary>
    /// <param name="list">The list it belongs to.</param>
    /// <param name="categoryId">Which category.</param>
    /// <param name="name">The new name; a blank one is refused.</param>
    /// <returns>The previous name, or <see langword="null"/> when nothing changed.</returns>
    public static string? RenameCategory(TaskList list, string? categoryId, string? name)
    {
        TaskCategory? category = FindCategory(list, categoryId);

        if (category is null || IsBlank(name))
        {
            return null;
        }

        string previous = category.Name;
        category.Name = name.Trim();

        return previous == category.Name ? null : previous;
    }

    /// <summary>
    /// Removes a category, items included.
    /// </summary>
    /// <param name="list">The list it belongs to.</param>
    /// <param name="categoryId">Which category.</param>
    /// <returns>What to hand <see cref="Restore"/> to put it back, or <see langword="null"/>.</returns>
    public static ListRemoval? RemoveCategory(TaskList list, string? categoryId)
    {
        ArgumentNullException.ThrowIfNull(list);

        int index = IndexOfCategory(list, categoryId);

        if (index < 0)
        {
            return null;
        }

        TaskCategory category = list.Categories[index];
        list.Categories.RemoveAt(index);

        return new CategoryRemoval(index, category);
    }

    /* ---------------------------------------------------------------- reordering */

    /// <summary>
    /// Moves a category to a position.
    /// </summary>
    /// <param name="list">The list to reorder.</param>
    /// <param name="categoryId">Which category.</param>
    /// <param name="toIndex">Where it should end up.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    public static bool MoveCategory(TaskList list, string? categoryId, int toIndex)
    {
        ArgumentNullException.ThrowIfNull(list);

        int from = IndexOfCategory(list, categoryId);

        if (from < 0)
        {
            return false;
        }

        int to = Clamp(toIndex, list.Categories.Count - 1);

        if (to == from)
        {
            return false;
        }

        TaskCategory category = list.Categories[from];
        list.Categories.RemoveAt(from);
        list.Categories.Insert(to, category);

        return true;
    }

    /// <summary>
    /// Moves a category up or down by one position.
    /// </summary>
    /// <param name="list">The list to reorder.</param>
    /// <param name="categoryId">Which category.</param>
    /// <param name="delta">-1 to move it up, 1 to move it down.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    public static bool MoveCategoryBy(TaskList list, string? categoryId, int delta)
    {
        ArgumentNullException.ThrowIfNull(list);

        int from = IndexOfCategory(list, categoryId);

        return from >= 0 && MoveCategory(list, categoryId, from + delta);
    }

    /// <summary>
    /// Moves a category onto a drop slot, with the same convention as
    /// <see cref="MoveItemToSlot"/>.
    /// </summary>
    /// <param name="list">The list to reorder.</param>
    /// <param name="categoryId">Which category.</param>
    /// <param name="slotIndex">The slot, counted in the layout as it looks before the card leaves.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    public static bool MoveCategoryToSlot(TaskList list, string? categoryId, int slotIndex)
    {
        ArgumentNullException.ThrowIfNull(list);

        int from = IndexOfCategory(list, categoryId);

        if (from < 0)
        {
            return false;
        }

        int target = slotIndex;

        if (target > from)
        {
            target--;
        }

        return target != from && MoveCategory(list, categoryId, target);
    }

    /* --------------------------------------------------------------------- helpers */

    private static int IndexOfCategory(TaskList list, string? categoryId)
    {
        if (string.IsNullOrEmpty(categoryId))
        {
            return -1;
        }

        for (int i = 0; i < list.Categories.Count; i++)
        {
            if (list.Categories[i].Id == categoryId)
            {
                return i;
            }
        }

        return -1;
    }
}
