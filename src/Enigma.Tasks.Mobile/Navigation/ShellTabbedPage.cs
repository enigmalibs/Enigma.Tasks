using System;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// The root of the application's pages: a bar at the bottom of the screen, and one navigation stack per
/// tab, which keeps its place while another one is shown.
/// </summary>
/// <remarks>
/// Back on Android closes whatever is on top. Here that is an open dialog, which is drawn over the pages
/// and is on no stack; then the page above a tab's first one; then the tab itself, unless it is the one
/// the application starts on, which is left with the application.
/// </remarks>
public sealed class ShellTabbedPage : TabbedPage
{
    private readonly Func<bool> _closeOverlay;
    private readonly NavigationPage[] _stacks;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="closeOverlay">Closes an open dialog and says whether there was one.</param>
    /// <param name="stacks">The stack of each <see cref="ShellTab"/>, in their order.</param>
    public ShellTabbedPage(Func<bool> closeOverlay, params NavigationPage[] stacks)
    {
        ArgumentNullException.ThrowIfNull(closeOverlay);
        ArgumentNullException.ThrowIfNull(stacks);
        ArgumentOutOfRangeException.ThrowIfNotEqual(stacks.Length, Enum.GetValues<ShellTab>().Length);

        _closeOverlay = closeOverlay;
        _stacks = stacks;
        TabPlacement = TabPlacement.Bottom;
        Pages = new AvaloniaList<Page>(stacks);
        SelectedIndex = (int)ShellTab.Lists;

        // A TabbedPage takes the focus, for its keyboard shortcuts: a tap beside a text box would then
        // close the keyboard.
        Focusable = false;
    }

    /// <summary>
    /// Gets or sets the tab that is shown.
    /// </summary>
    public ShellTab SelectedTab
    {
        get => (ShellTab)SelectedIndex;
        set => SelectedIndex = (int)value;
    }

    /// <summary>
    /// Gets a tab's navigation stack.
    /// </summary>
    /// <param name="tab">Which tab.</param>
    /// <returns>The stack.</returns>
    public NavigationPage StackOf(ShellTab tab) => _stacks[(int)tab];

    /// <summary>
    /// Keeps <see cref="TabbedPage"/>'s template: a subclass is otherwise looked up by its own type, finds
    /// no theme, and draws nothing.
    /// </summary>
    protected override Type StyleKeyOverride => typeof(TabbedPage);

    /// <inheritdoc />
    /// <remarks>
    /// The base class already keeps the whole tab control clear of a camera cutout at the side of a phone
    /// held sideways, then tells the page to do the same: its content would be indented twice.
    /// </remarks>
    protected override void UpdateContentSafeAreaPadding()
    {
        base.UpdateContentSafeAreaPadding();

        if (CurrentPage is { } page)
        {
            page.SafeAreaPadding = new Thickness(0, page.SafeAreaPadding.Top, 0, page.SafeAreaPadding.Bottom);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Runs before the current stack is offered the button; <see langword="false"/> lets it have its turn.
    /// </remarks>
    protected override bool OnSystemBackButtonPressed()
    {
        if (_closeOverlay())
        {
            return true;
        }

        if (SelectedTab == ShellTab.Lists || StackOf(SelectedTab).StackDepth > 1)
        {
            return base.OnSystemBackButtonPressed();
        }

        SelectedTab = ShellTab.Lists;

        return true;
    }
}
