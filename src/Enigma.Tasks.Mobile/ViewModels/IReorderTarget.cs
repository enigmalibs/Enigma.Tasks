namespace Enigma.Tasks.Mobile.ViewModels;

/// <summary>
/// A ViewModel that holds cards or rows in an order the user decides, by dragging them.
/// </summary>
/// <remarks>
/// The view finds it behind the <c>ItemsControl</c> that shows the cards, and goes no further than "dropped
/// in this gap". What that does to a list is the model's decision.
/// </remarks>
public interface IReorderTarget
{
    /// <summary>
    /// Says whether something being dragged can be dropped here.
    /// </summary>
    /// <param name="dragged">The card or the row, as the view shows it.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    bool CanTake(object dragged);

    /// <summary>
    /// Puts what was dragged in a gap.
    /// </summary>
    /// <param name="dragged">The card or the row.</param>
    /// <param name="slotIndex">The gap, counted while what is dragged is still at its old place.</param>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    bool Drop(object dragged, int slotIndex);
}
