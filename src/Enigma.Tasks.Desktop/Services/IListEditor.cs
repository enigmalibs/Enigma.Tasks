using System;
using System.Collections.Generic;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Changes the structure of the open list — categories and items — and remembers the last thing
/// deleted so it can be put back.
/// </summary>
/// <remarks>
/// Every method works on the list <see cref="IActiveListService.Current"/> points at, applies the
/// change through the model, and schedules a save. A method that returns <see langword="false"/>
/// or <see langword="null"/> changed nothing at all, which is what lets the page decide whether
/// to update anything.
/// </remarks>
public interface IListEditor
{
    /// <summary>
    /// Raised when <see cref="AddFromCatalog"/> added something, so a page showing the list redraws it.
    /// </summary>
    event EventHandler? ItemsAdded;

    /// <summary>
    /// Gets a value indicating whether there is a deletion to undo.
    /// </summary>
    bool CanUndo { get; }

    /// <summary>
    /// Gets the name of whatever was deleted last, for the message that offers to undo it.
    /// </summary>
    string? UndoLabel { get; }

    /// <summary>
    /// Adds a category at the end of the list.
    /// </summary>
    /// <param name="name">Its name; blank falls back to the default.</param>
    /// <returns>The new category, or <see langword="null"/> when no list is open.</returns>
    TaskCategory? AddCategory(string? name);

    /// <summary>
    /// Renames a category.
    /// </summary>
    /// <param name="category">The category to rename.</param>
    /// <param name="name">Its new name; a blank one is refused.</param>
    /// <returns><see langword="true"/> when the name actually changed.</returns>
    bool RenameCategory(TaskCategory category, string? name);

    /// <summary>
    /// Removes a category, items included, and remembers it for <see cref="Undo"/>.
    /// </summary>
    /// <param name="category">The category to remove.</param>
    /// <returns><see langword="true"/> when it was removed.</returns>
    bool RemoveCategory(TaskCategory category);

    /// <summary>
    /// Adds an item at the end of a category.
    /// </summary>
    /// <param name="category">The category to add to.</param>
    /// <param name="text">The item's label; a blank one is refused.</param>
    /// <returns>The new item, or <see langword="null"/> when nothing was added.</returns>
    TaskItem? AddItem(TaskCategory category, string? text);

    /// <summary>
    /// Adds items picked in a catalog, each to the category of the same name or else to a new one, and
    /// says how many went in. An item the list already holds is skipped.
    /// </summary>
    /// <param name="catalog">The catalog; left untouched.</param>
    /// <param name="pickedItemIds">Which of its items to add.</param>
    /// <returns>How many items were added.</returns>
    int AddFromCatalog(TaskList catalog, IReadOnlySet<string> pickedItemIds);

    /// <summary>
    /// Renames an item.
    /// </summary>
    /// <param name="item">The item to rename.</param>
    /// <param name="text">Its new label; a blank one is refused.</param>
    /// <returns><see langword="true"/> when the label actually changed.</returns>
    bool RenameItem(TaskItem item, string? text);

    /// <summary>
    /// Removes an item, and remembers it for <see cref="Undo"/>.
    /// </summary>
    /// <param name="item">The item to remove.</param>
    /// <returns><see langword="true"/> when it was removed.</returns>
    bool RemoveItem(TaskItem item);

    /// <summary>
    /// Moves a category up or down by one.
    /// </summary>
    /// <param name="category">The category to move.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    bool MoveCategory(TaskCategory category, int delta);

    /// <summary>
    /// Moves an item up or down by one, hopping into the neighbouring category at a bound.
    /// </summary>
    /// <param name="item">The item to move.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    bool MoveItem(TaskItem item, int delta);

    /// <summary>
    /// Puts back the last thing deleted.
    /// </summary>
    /// <returns><see langword="true"/> when something was put back.</returns>
    bool Undo();

    /// <summary>
    /// Forgets the last deletion — called when a different list is opened, because an undo
    /// descriptor belongs to the list it came from.
    /// </summary>
    void ForgetUndo();
}
