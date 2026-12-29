using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Moves what the open list holds: the part of <see cref="IListEditor"/> a drag needs.
/// </summary>
public interface IListMover
{
    /// <summary>
    /// Moves a category up or down by one.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    bool MoveCategory(TaskCategory category, int delta);

    /// <summary>
    /// Moves an item up or down by one, hopping into the neighbouring category at a bound.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    bool MoveItem(TaskItem item, int delta);

    /// <summary>
    /// Moves a category onto a drop slot.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <param name="slotIndex">The gap it goes to, counted while the category is still at its old place.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    bool MoveCategoryToSlot(TaskCategory category, int slotIndex);

    /// <summary>
    /// Moves an item onto a drop slot, of its own category or of another one.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="to">The category it goes to.</param>
    /// <param name="slotIndex">The gap it goes to, counted while the item is still at its old place.</param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    bool MoveItemToSlot(TaskItem item, TaskCategory to, int slotIndex);
}
