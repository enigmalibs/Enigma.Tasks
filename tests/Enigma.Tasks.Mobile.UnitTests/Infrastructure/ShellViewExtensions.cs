using Avalonia.Controls;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Views;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// What a test looks for in a shell: its tabs, and the pages of the one that is shown.
/// </summary>
public static class ShellViewExtensions
{
    extension(ShellView shell)
    {
        /// <summary>
        /// Gets the tabs.
        /// </summary>
        public ShellTabbedPage Tabs => Assert.IsType<ShellTabbedPage>(shell.NavigationHost.Page);

        /// <summary>
        /// Gets the navigation stack of the tab that is shown.
        /// </summary>
        public NavigationPage Stack => shell.Tabs.StackOf(shell.Tabs.SelectedTab);
    }
}
