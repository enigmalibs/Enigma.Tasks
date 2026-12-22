using System;
using System.Collections.Generic;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IListEditor"/>.
/// </summary>
/// <remarks>
/// Undo is deliberately one level deep, and only for deletions. Deleting is the one gesture
/// here that destroys something a user cannot reconstruct by looking at the screen; renaming and
/// reordering are visible, immediate and as easy to undo by hand as by command. A full undo
/// stack would be a second model of the list to keep in step with the first. Not sealed so
/// <see cref="CatalogEditor"/> can edit the open catalog with the same code.
/// </remarks>
public class ListEditor : IListEditor
{
    private readonly IActiveListService _lists;
    private readonly ListOperations _operations;
    private readonly CatalogOperations _catalogs;
    private readonly IInfoBarService _infoBar;

    private ListRemoval? _removal;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The list being edited.</param>
    /// <param name="operations">The model rules.</param>
    /// <param name="catalogs">The rules for adding items from a catalog.</param>
    /// <param name="infoBar">Where a deletion is announced.</param>
    public ListEditor(
        IActiveListService lists,
        ListOperations operations,
        CatalogOperations catalogs,
        IInfoBarService infoBar)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(infoBar);

        _lists = lists;
        _operations = operations;
        _catalogs = catalogs;
        _infoBar = infoBar;

        // An undo descriptor holds a category or an item that belongs to one list; restoring it
        // into another would be nonsense.
        _lists.CurrentChanged += (_, _) => ForgetUndo();
    }

    /// <inheritdoc />
    public event EventHandler? ItemsAdded;

    /// <inheritdoc />
    public bool CanUndo => _removal is not null;

    /// <inheritdoc />
    public string? UndoLabel => _removal?.Label;

    private TaskList? List => _lists.Current?.List;

    /// <inheritdoc />
    public TaskCategory? AddCategory(string? name)
    {
        if (List is not { } list)
        {
            return null;
        }

        TaskCategory category = _operations.AddCategory(list, name);
        _lists.Touch();

        return category;
    }

    /// <inheritdoc />
    public bool RenameCategory(TaskCategory category, string? name)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (List is not { } list || ListOperations.RenameCategory(list, category.Id, name) is null)
        {
            return false;
        }

        _lists.Touch();

        return true;
    }

    /// <inheritdoc />
    public bool RemoveCategory(TaskCategory category)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (List is not { } list || ListOperations.RemoveCategory(list, category.Id) is not { } removal)
        {
            return false;
        }

        Remember(removal, Messages.CategoryDeleted(removal.Label));

        return true;
    }

    /// <inheritdoc />
    public TaskItem? AddItem(TaskCategory category, string? text)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (List is not { } list || _operations.AddItem(list, category.Id, text) is not { } item)
        {
            return null;
        }

        _lists.Touch();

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
            _lists.Touch();
            ItemsAdded?.Invoke(this, EventArgs.Empty);

            _ = _infoBar.ShowAsync(bar =>
            {
                bar.Title = Strings.ItemsAddedTitle;
                bar.Message = Messages.ItemsAdded(added, list.Name);
                bar.Severity = InfoBarSeverity.Success;
            });
        }

        return added;
    }

    /// <inheritdoc />
    public bool RenameItem(TaskItem item, string? text)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (List is not { } list || ListOperations.RenameItem(list, item.Id, text) is null)
        {
            return false;
        }

        _lists.Touch();

        return true;
    }

    /// <inheritdoc />
    public bool RemoveItem(TaskItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (List is not { } list || ListOperations.RemoveItem(list, item.Id) is not { } removal)
        {
            return false;
        }

        Remember(removal, Messages.ItemDeleted(removal.Label));

        return true;
    }

    /// <inheritdoc />
    public bool MoveCategory(TaskCategory category, int delta)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (List is not { } list || !ListOperations.MoveCategoryBy(list, category.Id, delta))
        {
            return false;
        }

        _lists.Touch();

        return true;
    }

    /// <inheritdoc />
    public bool MoveItem(TaskItem item, int delta)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (List is not { } list || !ListOperations.MoveItemBy(list, item.Id, delta))
        {
            return false;
        }

        _lists.Touch();

        return true;
    }

    /// <inheritdoc />
    public bool Undo()
    {
        if (List is not { } list || _removal is not { } removal || !ListOperations.Restore(list, removal))
        {
            return false;
        }

        _removal = null;
        _lists.Touch();

        _ = _infoBar.ShowAsync(bar =>
        {
            bar.Title = Strings.DoneTitle;
            bar.Message = Messages.Restored(removal.Label);
            bar.Severity = InfoBarSeverity.Success;
        });

        return true;
    }

    /// <inheritdoc />
    public void ForgetUndo() => _removal = null;

    private void Remember(ListRemoval removal, string message)
    {
        _removal = removal;
        _lists.Touch();

        _ = _infoBar.ShowAsync(bar =>
        {
            bar.Title = Strings.DeletedTitle;
            bar.Message = message;
            bar.Severity = InfoBarSeverity.Info;
        });
    }
}
