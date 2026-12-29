using System;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Views;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// The root of the application's pages: a bar at the bottom of the screen, and one navigation stack per
/// tab, which keeps its place while another one is shown.
/// </summary>
/// <remarks>
/// Back on Android closes whatever is on top. Here that is an open dialog, which is drawn over the pages
/// and is on no stack; then the page above a tab's first one; then the tab itself, unless it is the one
/// the application starts on, which is left with the application. A tap on the tab that is shown goes back
/// to its first page.
/// </remarks>
public sealed class ShellTabbedPage : TabbedPage
{
    private readonly Func<bool> _closeOverlay;
    private readonly BackgroundTasks _background;
    private readonly NavigationPage[] _stacks;
    private TabControl? _tabs;
    private ShellTab _shownAtPress;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="closeOverlay">Closes an open dialog and says whether there was one.</param>
    /// <param name="background">Watches a transition, which is not waited for.</param>
    /// <param name="stacks">The stack of each <see cref="ShellTab"/>, in their order.</param>
    public ShellTabbedPage(Func<bool> closeOverlay, BackgroundTasks background, params NavigationPage[] stacks)
    {
        ArgumentNullException.ThrowIfNull(closeOverlay);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(stacks);
        ArgumentOutOfRangeException.ThrowIfNotEqual(stacks.Length, Enum.GetValues<ShellTab>().Length);

        _closeOverlay = closeOverlay;
        _background = background;
        _stacks = stacks;
        TabPlacement = TabPlacement.Bottom;
        Pages = new AvaloniaList<Page>(stacks);
        SelectedIndex = (int)ShellTab.Lists;

        // A TabbedPage takes the focus, for its keyboard shortcuts: a tap beside a text box would then
        // close the keyboard.
        Focusable = false;

        AddHandler(PointerPressedEvent, OnPointerPressing, RoutingStrategies.Tunnel);
        AddHandler(TappedEvent, OnTapped);

        // The second of two quick taps, one to show the tab and one to go back to its first page.
        AddHandler(DoubleTappedEvent, OnTapped);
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
    /// Gets the bar at the bottom, once the templates are there.
    /// </summary>
    internal Border? TabStrip { get; private set; }

    /// <summary>
    /// Gets a tab's navigation stack.
    /// </summary>
    /// <param name="tab">Which tab.</param>
    /// <returns>The stack.</returns>
    public NavigationPage StackOf(ShellTab tab) => _stacks[(int)tab];

    /// <summary>
    /// Ends the pages where the keyboard starts, so that they can scroll to what it would cover.
    /// </summary>
    /// <param name="insets">Where the keyboard is.</param>
    public void MakeRoomFor(KeyboardInsets insets)
    {
        Thickness margin = new(0, 0, 0, insets.PagesBelow(TabStrip?.Bounds.Height ?? 0));

        foreach (NavigationPage stack in _stacks)
        {
            stack.Margin = margin;
        }
    }

    /// <summary>
    /// Keeps <see cref="TabbedPage"/>'s template: a subclass is otherwise looked up by its own type, finds
    /// no theme, and draws nothing.
    /// </summary>
    protected override Type StyleKeyOverride => typeof(TabbedPage);

    /// <inheritdoc />
    /// <remarks>
    /// The bar is a part of the tab control's template, and the tab control one of this page's.
    /// </remarks>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);

        if (_tabs is not null)
        {
            _tabs.TemplateApplied -= OnTabsTemplateApplied;
        }

        TabStrip = null;
        _tabs = e.NameScope.Find<TabControl>("PART_TabControl");

        if (_tabs is not null)
        {
            _tabs.TemplateApplied += OnTabsTemplateApplied;
        }
    }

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

    private void OnTabsTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        => TabStrip = e.NameScope.Find<Border>("PART_TabStrip");

    /// <summary>
    /// Remembers which tab was shown before the finger went down: by the time a tap is over, the tab it hit
    /// is the one that is shown.
    /// </summary>
    private void OnPointerPressing(object? sender, PointerPressedEventArgs e) => _shownAtPress = SelectedTab;

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is Visual source &&
            source.FindAncestorOfType<TabItem>(includeSelf: true)?.Content == StackOf(_shownAtPress))
        {
            _background.Watch(StackOf(_shownAtPress).PopToRootAsync());
        }
    }
}
