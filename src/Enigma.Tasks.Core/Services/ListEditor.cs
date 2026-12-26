using System;
using System.Collections.Generic;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Default <see cref="IListEditor"/>.
/// </summary>
/// <remarks>
/// Undo is deliberately one level deep, and only for deletions. Deleting is the one gesture here that
/// destroys something a user cannot reconstruct by looking at the screen; renaming and reordering are
/// visible, immediate and as easy to undo by hand as by command. A full undo stack would be a second model of
/// the list to keep in step with the first. Not sealed so <see cref="CatalogEditor"/> can edit the open
/// catalog with the very same code.
/// </remarks>
public class ListEditor : IListEditor
{
    private readonly IActiveListService _lists;
    private readonly ListOperations _operations;
    private readonly CatalogOperations _catalogs;
    private readonly IEditorMessages _messages;
    private ListRemoval? _removal;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">Which list is open, and where a change becomes a scheduled save.</param>
    /// <param name="operations">The model's rules for every change.</param>
    /// <param name="catalogs">The rules for adding a catalog's items.</param>
    /// <param name="messages">Says what an edit did.</param>
    public ListEditor(
        IActiveListService lists,
        ListOperations operations,
        CatalogOperations catalogs,
        IEditorMessages messages)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(messages);

        _lists = lists;
        _operations = operations;
        _catalogs = catalogs;
        _messages = messages;

        // A removal holds a category or an item of one list; restoring it into another would be
        // nonsense.
        _lists.CurrentChanged += (_, _) => _removal = null;
    }

    /// <inheritdoc />
    public event EventHandler? StructureChanged;

    /// <inheritdoc />
    public event EventHandler? ItemsAdded;

    /// <inheritdoc />
    public bool CanUndo => _removal is not null;

    private TaskList? List => _lists.Current?.List;

    /// <inheritdoc />
    public bool Toggle(TaskItem item, bool done)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (List is not { } list || item.Done == done || ListOperations.Toggle(list, item.Id, done) is null)
        {
            return false;
        }

        _lists.Touch();

        return true;
    }

    /// <inheritdoc />
    public int SetAllDone(TaskCategory? category, bool done)
    {
        if (List is not { } list)
        {
            return 0;
        }

        int changed = ListOperations.SetAllDone(list, done, category?.Id);

        if (changed > 0)
        {
            Changed();
        }

        return changed;
    }

    /// <inheritdoc />
    public TaskCategory? AddCategory(string? name)
    {
        if (List is not { } list)
        {
            return null;
        }

        TaskCategory category = _operations.AddCategory(list, name);
        Changed();

        return category;
    }

    /// <inheritdoc />
    public bool RenameCategory(TaskCategory category, string? name)
    {
        ArgumentNullException.ThrowIfNull(category);

        return List is { } list && ListOperations.RenameCategory(list, category.Id, name) is not null && Changed();
    }

    /// <inheritdoc />
    public bool RemoveCategory(TaskCategory category)
    {
        ArgumentNullException.ThrowIfNull(category);

        return List is { } list && ListOperations.RemoveCategory(list, category.Id) is { } removal && Remember(removal);
    }

    /// <inheritdoc />
    public TaskItem? AddItem(TaskCategory category, string? text)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (List is not { } list || _operations.AddItem(list, category.Id, text) is not { } item)
        {
            return null;
        }

        Changed();

        return item;
    }

    /// <inheritdoc />
    public int AddFromCatalog(TaskList catalog, IReadOnlySet<string> pickedItemIds)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pickedItemIds);

        if (List is not { } list)
        {
            return 0;
        }

        int added = _catalogs.AddFromCatalog(list, catalog, pickedItemIds);

        if (added > 0)
        {
            Changed();
            ItemsAdded?.Invoke(this, EventArgs.Empty);
        }

        _messages.ShowAdded(added, list.Name);

        return added;
    }

    /// <inheritdoc />
    public bool RenameItem(TaskItem item, string? text)
    {
        ArgumentNullException.ThrowIfNull(item);

        return List is { } list && ListOperations.RenameItem(list, item.Id, text) is not null && Changed();
    }

    /// <inheritdoc />
    public bool RemoveItem(TaskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return List is { } list && ListOperations.RemoveItem(list, item.Id) is { } removal && Remember(removal);
    }

    /// <inheritdoc />
    public bool MoveCategory(TaskCategory category, int delta)
    {
        ArgumentNullException.ThrowIfNull(category);

        return List is { } list && ListOperations.MoveCategoryBy(list, category.Id, delta) && Changed();
    }

    /// <inheritdoc />
    public bool MoveItem(TaskItem item, int delta)
    {
        ArgumentNullException.ThrowIfNull(item);

        return List is { } list && ListOperations.MoveItemBy(list, item.Id, delta) && Changed();
    }

    /// <inheritdoc />
    public bool MoveCategoryToSlot(TaskCategory category, int slotIndex)
    {
        ArgumentNullException.ThrowIfNull(category);

        return List is { } list && ListOperations.MoveCategoryToSlot(list, category.Id, slotIndex) && Changed();
    }

    /// <inheritdoc />
    public bool MoveItemToSlot(TaskItem item, TaskCategory to, int slotIndex)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(to);

        return List is { } list && ListOperations.MoveItemToSlot(list, item.Id, to.Id, slotIndex) && Changed();
    }

    /// <inheritdoc />
    public bool Undo()
    {
        if (List is not { } list || _removal is not { } removal || !ListOperations.Restore(list, removal))
        {
            return false;
        }

        _removal = null;
        Changed();
        _messages.ShowRestored(removal);

        return true;
    }

    private bool Remember(ListRemoval removal)
    {
        _removal = removal;
        Changed();
        _messages.ShowDeleted(removal, () => Undo());

        return true;
    }

    /// <summary>
    /// Schedules the save and tells the page to rebuild.
    /// </summary>
    /// <returns><see langword="true"/>, so a change can end a condition chain.</returns>
    private bool Changed()
    {
        _lists.Touch();
        StructureChanged?.Invoke(this, EventArgs.Empty);

        return true;
    }
}
