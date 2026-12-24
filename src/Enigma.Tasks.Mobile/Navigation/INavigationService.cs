using System.Threading.Tasks;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// Moves between pages, from a ViewModel that never sees one.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Builds a fresh navigation stack rooted at the Lists page, and makes it the one navigated.
    /// </summary>
    /// <returns>The stack, for the shell to host.</returns>
    /// <remarks>Called once per activity: Android can re-create the activity, and each gets its own tree.</remarks>
    ShellNavigationPage CreateRoot();

    /// <summary>
    /// Shows a page on top of the current one.
    /// </summary>
    /// <param name="page">Which page.</param>
    /// <returns>A task that completes once the page is shown.</returns>
    Task PushAsync(ShellPage page);

    /// <summary>
    /// Goes back to the previous page.
    /// </summary>
    /// <returns>A task that completes once the page is gone.</returns>
    Task GoBackAsync();

    /// <summary>
    /// Goes back several pages at once, with a single transition.
    /// </summary>
    /// <param name="pages">How many pages to leave; never the root.</param>
    /// <returns>A task that completes once the pages are gone.</returns>
    Task GoBackAsync(int pages);

    /// <summary>
    /// Shows a page directly above the root, dropping every page in between — how a flow of several
    /// pages ends, so Back from the page it lands on returns to the Lists page. Given the Lists page, it
    /// goes back to the root.
    /// </summary>
    /// <param name="page">Which page.</param>
    /// <returns>A task that completes once the page is shown and the stack is trimmed.</returns>
    Task ResetToAsync(ShellPage page);
}
