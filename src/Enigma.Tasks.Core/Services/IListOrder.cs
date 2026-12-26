using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// The order the user puts the lists in: the part of <see cref="IActiveListService"/> for a page that lets them.
/// </summary>
public interface IListOrder
{
    /// <summary>
    /// Moves a list up or down by one, and remembers the order on this device.
    /// </summary>
    /// <param name="entry">The list to move.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    bool Move(WorkspaceEntry entry, int delta);

    /// <summary>
    /// Moves a list onto a drop slot, and remembers the order on this device.
    /// </summary>
    /// <param name="entry">The list to move.</param>
    /// <param name="slotIndex">The gap it goes to, counted while the list is still at its old place.</param>
    /// <returns><see langword="true"/> when the order actually changed.</returns>
    bool MoveToSlot(WorkspaceEntry entry, int slotIndex);
}
