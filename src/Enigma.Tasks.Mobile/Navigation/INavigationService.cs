using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// Moves between pages, from a ViewModel that never sees one.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Builds the tabs, each with a fresh navigation stack on its first page, and makes them the ones
    /// navigated. The Lists tab is shown.
    /// </summary>
    /// <returns>The tabs, for the shell to host.</returns>
    /// <remarks>Called once per activity: Android can re-create the activity, and each gets its own tree.</remarks>
    ShellTabbedPage CreateRoot();

    /// <summary>
    /// Shows a page, in the tab it belongs to: on top of that tab's current one, or, when it is the tab's
    /// first page, by going back to it.
    /// </summary>
    /// <param name="page">Which page.</param>
    /// <param name="cancellationToken">Stays where it is, unless the pages are moving already.</param>
    /// <returns>A task that completes once the page is shown.</returns>
    Task PushAsync(ShellPage page, CancellationToken cancellationToken = default);

    /// <summary>
    /// Goes back one or several pages, with a single transition.
    /// </summary>
    /// <param name="tab">
    /// The tab the page to leave is in. The user may have gone to another one while whatever leads back
    /// was running, and must stay there.
    /// </param>
    /// <param name="pages">How many pages to leave; never the tab's first one.</param>
    /// <param name="cancellationToken">Stays where it is, unless the pages are moving already.</param>
    /// <returns>A task that completes once the pages are gone.</returns>
    Task GoBackAsync(ShellTab tab, int pages = 1, CancellationToken cancellationToken = default);

    /// <summary>
    /// Leaves a page directly above its tab's first one, dropping every page in between — how a flow of
    /// several pages ends, so Back from the page it lands on returns to the first. Given a tab's first
    /// page, it goes back to it. The tab that is shown stays shown.
    /// </summary>
    /// <param name="page">Which page.</param>
    /// <param name="cancellationToken">Stays where it is, unless the pages are moving already.</param>
    /// <returns>A task that completes once the page is there and the stack is trimmed.</returns>
    Task ResetToAsync(ShellPage page, CancellationToken cancellationToken = default);
}
