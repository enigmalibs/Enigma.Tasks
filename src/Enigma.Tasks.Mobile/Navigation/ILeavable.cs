namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// A page's ViewModel that has something to stop when the page is left.
/// </summary>
/// <remarks>
/// It outlives its page, which is built again each time it is shown.
/// </remarks>
public interface ILeavable
{
    /// <summary>
    /// Runs when another page takes the place of this one: over it, under it, or in another tab.
    /// </summary>
    void OnLeft();
}
