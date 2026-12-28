using System;
using System.Diagnostics.CodeAnalysis;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Operations;

/// <summary>
/// Every change a list can undergo, in one place: creating, renaming, adding, removing,
/// ticking and reordering.
/// </summary>
/// <remarks>
/// <para>
/// This is the port of the Listes web app's <c>js/core.js</c>, rule for rule, so that a list
/// edited here and a list edited there end up in the same state. Nothing in this class touches
/// the file system, a dispatcher or a ViewModel: it changes the object it is handed and hands
/// back what the caller needs to undo it.
/// </para>
/// <para>
/// Blank names and blank item texts are refused rather than written — that is what makes an
/// accidental Enter in a rename box a no-op instead of a nameless category.
/// </para>
/// </remarks>
public sealed partial class ListOperations
{
    private readonly IListIdGenerator _ids;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="ids">The generator new categories and items take their identifiers from.</param>
    public ListOperations(IListIdGenerator ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        _ids = ids;
    }

    /* ------------------------------------------------------------------ creation */

    /// <summary>
    /// Creates an empty list.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <returns>The new list.</returns>
    public TaskList CreateList(string? name = null)
        => new(IsBlank(name) ? ListSchema.DefaultListName : name.Trim());

    /// <summary>
    /// Creates a category, detached from any list.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <returns>The new category.</returns>
    public TaskCategory CreateCategory(string? name = null)
        => new(_ids.NewId("c"), IsBlank(name) ? ListSchema.DefaultCategoryName : name.Trim());

    /// <summary>
    /// Creates an item, detached from any category.
    /// </summary>
    /// <param name="text">Its label.</param>
    /// <param name="done">Whether it starts ticked.</param>
    /// <returns>The new item.</returns>
    public TaskItem CreateItem(string? text, bool done = false)
        => new(_ids.NewId("i"), text is null ? string.Empty : text.Trim(), done);

    /* ----------------------------------------------------------------- mutations */

    /// <summary>
    /// Renames the list.
    /// </summary>
    /// <param name="list">The list to rename.</param>
    /// <param name="name">The new name; a blank one is refused.</param>
    /// <returns>The previous name, or <see langword="null"/> when nothing changed.</returns>
    public static string? RenameList(TaskList list, string? name)
    {
        ArgumentNullException.ThrowIfNull(list);

        if (IsBlank(name))
        {
            return null;
        }

        string previous = list.Name;
        list.Name = name.Trim();

        return previous == list.Name ? null : previous;
    }

    /// <summary>
    /// Puts back whatever <see cref="RemoveItem"/> or <see cref="RemoveCategory"/> took out.
    /// </summary>
    /// <param name="list">The list to restore into.</param>
    /// <param name="removal">What was removed.</param>
    /// <returns><see langword="true"/> when it went back.</returns>
    public static bool Restore(TaskList list, ListRemoval? removal)
    {
        ArgumentNullException.ThrowIfNull(list);

        switch (removal)
        {
            case CategoryRemoval category:
                list.Categories.Insert(Clamp(category.Index, list.Categories.Count), category.Category);
                return true;

            case ItemRemoval item:
                TaskCategory? target = FindCategory(list, item.CategoryId);

                if (target is null)
                {
                    return false;
                }

                target.Items.Insert(Clamp(item.Index, target.Items.Count), item.Item);
                return true;

            default:
                return false;
        }
    }

    /* --------------------------------------------------------------------- copies */

    /// <summary>
    /// Deep-copies a list.
    /// </summary>
    /// <param name="list">The list to copy.</param>
    /// <param name="withNewIds">
    /// <see langword="true"/> to hand the copy brand new identifiers, which is what a duplicate
    /// needs so the two lists never share one.
    /// </param>
    /// <returns>The copy.</returns>
    public TaskList Clone(TaskList list, bool withNewIds = false)
    {
        ArgumentNullException.ThrowIfNull(list);

        TaskList copy = new(list.Name);

        foreach (TaskCategory category in list.Categories)
        {
            TaskCategory categoryCopy = new(withNewIds ? _ids.NewId("c") : category.Id, category.Name);

            foreach (TaskItem item in category.Items)
            {
                categoryCopy.Items.Add(new TaskItem(
                    withNewIds ? _ids.NewId("i") : item.Id,
                    item.Text,
                    item.Done));
            }

            copy.Categories.Add(categoryCopy);
        }

        return copy;
    }

    /* --------------------------------------------------------------------- helpers */

    private static bool IsBlank([NotNullWhen(false)] string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>
    /// Keeps an index inside <c>[0, length]</c>, treating "no index given" as "at the end" —
    /// the web app's <c>clampIndex</c>.
    /// </summary>
    /// <param name="index">The wanted index, or <see langword="null"/>.</param>
    /// <param name="length">The upper bound.</param>
    /// <returns>The index to use.</returns>
    private static int Clamp(int? index, int length)
    {
        if (index is not { } value)
        {
            return length;
        }

        return value < 0 ? 0 : value > length ? length : value;
    }
}
