using System;
using System.Collections.Generic;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Operations;

/// <summary>
/// How lists and catalogs turn into each other: saving a list as a catalog, building a list from
/// the items picked in a catalog, and adding picked items to a list that already exists.
/// </summary>
/// <remarks>
/// <para>
/// A catalog is an ordinary list whose items are all unticked. Every result here is a snapshot: it
/// gets identifiers of its own and keeps no link to where it came from, so editing a catalog never
/// changes a list built from it.
/// </para>
/// <para>
/// Two catalog items are "the same" as a list item when their categories have the same name and
/// their texts are the same, both compared trimmed and with <see cref="StringComparison.InvariantCultureIgnoreCase"/>.
/// </para>
/// </remarks>
public sealed class CatalogOperations
{
    private readonly ListOperations _operations;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="operations">Creates lists, categories and items, with fresh identifiers.</param>
    public CatalogOperations(ListOperations operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        _operations = operations;
    }

    /// <summary>
    /// Copies a list into a catalog.
    /// </summary>
    /// <param name="list">The list to copy; left untouched.</param>
    /// <returns>A copy with the same name, categories and items, fresh identifiers, nothing ticked.</returns>
    public TaskList ToCatalog(TaskList list)
    {
        ArgumentNullException.ThrowIfNull(list);

        TaskList catalog = _operations.Clone(list, withNewIds: true);
        ListOperations.SetAllDone(catalog, done: false);

        return catalog;
    }

    /// <summary>
    /// Builds a new list out of the items picked in a catalog.
    /// </summary>
    /// <param name="catalog">The catalog to pick from; left untouched.</param>
    /// <param name="pickedItemIds">The identifiers of the catalog items to take.</param>
    /// <param name="name">
    /// The new list's name; blank falls back to the catalog's name, then to
    /// <see cref="ListSchema.DefaultListName"/>.
    /// </param>
    /// <returns>
    /// The list: the picked items only, unticked, in the catalog's category and item order, with
    /// fresh identifiers. A category none of whose items was picked is left out.
    /// </returns>
    public TaskList CreateFromCatalog(TaskList catalog, IReadOnlySet<string> pickedItemIds, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pickedItemIds);

        TaskList list = _operations.CreateList(string.IsNullOrWhiteSpace(name) ? catalog.Name : name);

        foreach (TaskCategory source in catalog.Categories)
        {
            TaskCategory? target = null;

            foreach (TaskItem item in source.Items)
            {
                if (!pickedItemIds.Contains(item.Id) || string.IsNullOrWhiteSpace(item.Text))
                {
                    continue;
                }

                target ??= AppendCategory(list, source.Name);
                target.Items.Add(_operations.CreateItem(item.Text));
            }
        }

        return list;
    }

    /// <summary>
    /// Finds the catalog items a list already holds.
    /// </summary>
    /// <param name="list">The list to look in.</param>
    /// <param name="catalog">The catalog whose items are looked for.</param>
    /// <returns>The identifiers of the catalog items already in the list.</returns>
    public static IReadOnlySet<string> PresentItemIds(TaskList list, TaskList catalog)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(catalog);

        HashSet<string> present = new(StringComparer.Ordinal);

        foreach (TaskCategory category in catalog.Categories)
        {
            foreach (TaskItem item in category.Items)
            {
                if (Contains(list, category.Name, item.Text))
                {
                    present.Add(item.Id);
                }
            }
        }

        return present;
    }

    /// <summary>
    /// Adds the items picked in a catalog to a list.
    /// </summary>
    /// <param name="list">The list to add to.</param>
    /// <param name="catalog">The catalog to pick from; left untouched.</param>
    /// <param name="pickedItemIds">The identifiers of the catalog items to add.</param>
    /// <returns>How many items were added.</returns>
    /// <remarks>
    /// Each item goes, unticked and with a fresh identifier, at the end of the list's first category
    /// with the same name as its catalog category, or into a new category appended at the end of the
    /// list. An item the list already holds — including one added earlier in the same call — is
    /// skipped, so the list never ends up with the same item twice.
    /// </remarks>
    public int AddFromCatalog(TaskList list, TaskList catalog, IReadOnlySet<string> pickedItemIds)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pickedItemIds);

        int added = 0;

        foreach (TaskCategory source in catalog.Categories)
        {
            foreach (TaskItem item in source.Items)
            {
                if (!pickedItemIds.Contains(item.Id) ||
                    string.IsNullOrWhiteSpace(item.Text) ||
                    Contains(list, source.Name, item.Text))
                {
                    continue;
                }

                TaskCategory target = FirstNamed(list, source.Name) ?? AppendCategory(list, source.Name);
                target.Items.Add(_operations.CreateItem(item.Text));
                added++;
            }
        }

        return added;
    }

    private TaskCategory AppendCategory(TaskList list, string name)
    {
        TaskCategory category = _operations.CreateCategory(name);
        list.Categories.Add(category);

        return category;
    }

    private static bool Contains(TaskList list, string categoryName, string itemText)
    {
        foreach (TaskCategory category in list.Categories)
        {
            if (!SameName(category.Name, categoryName))
            {
                continue;
            }

            foreach (TaskItem item in category.Items)
            {
                if (SameName(item.Text, itemText))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static TaskCategory? FirstNamed(TaskList list, string name)
    {
        foreach (TaskCategory category in list.Categories)
        {
            if (SameName(category.Name, name))
            {
                return category;
            }
        }

        return null;
    }

    private static bool SameName(string? left, string? right)
        => string.Equals(left?.Trim(), right?.Trim(), StringComparison.InvariantCultureIgnoreCase);
}
