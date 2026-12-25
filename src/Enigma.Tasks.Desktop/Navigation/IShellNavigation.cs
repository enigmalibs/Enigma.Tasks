using Enigma.Avalonia.Desktop.Services;

namespace Enigma.Tasks.Desktop.Navigation;

/// <summary>
/// Owns the navigation rail: which pages exist, and how anything in the application moves
/// between them.
/// </summary>
/// <remarks>
/// A page's ViewModel must be able to say "now show the list I just opened" without reaching for
/// the window's ViewModel, which is why the rail lives in a service.
/// </remarks>
public interface IShellNavigation
{
    /// <summary>
    /// Gets the underlying navigation service the view binds to.
    /// </summary>
    INavigationService Service { get; }

    /// <summary>
    /// Gets the page this service last showed.
    /// </summary>
    ShellPage Current { get; }

    /// <summary>
    /// Selects the page the application opens on.
    /// </summary>
    /// <param name="page">Which page that is.</param>
    /// <remarks>
    /// Deliberately not done in the constructor: selecting a page builds it, and a page's
    /// ViewModel may itself depend on this service, which from inside this service's own
    /// constructor would build a second instance of it.
    /// </remarks>
    void Start(ShellPage page);

    /// <summary>
    /// Navigates to a page.
    /// </summary>
    /// <param name="page">The page to show.</param>
    void GoTo(ShellPage page);

    /// <summary>
    /// Names the rail's entries in the current language, and builds the page on screen again: a page reads
    /// its texts when it is built.
    /// </summary>
    void ShowLanguage();
}
