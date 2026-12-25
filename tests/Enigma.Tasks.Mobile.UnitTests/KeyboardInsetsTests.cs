using Avalonia;
using Enigma.Tasks.Mobile.Views;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The room the on-screen keyboard takes, on a window 800 high with a status bar of 24, a gesture bar of 20
/// and tabs of 65.
/// </summary>
public sealed class KeyboardInsetsTests
{
    private static readonly Thickness SafeArea = new(10, 24, 5, 20);

    [Fact]
    public void Closed_OnlyTheSystemsStripsAreAvoided()
    {
        // Android puts an empty rectangle at the bottom of the window, not an absent one.
        KeyboardInsets insets = KeyboardInsets.From(SafeArea, 800, new Rect(0, 780, 400, 0));

        Assert.Equal(SafeArea, insets.Overlay);
        Assert.Equal(0, insets.PagesBelow(65));
    }

    [Fact]
    public void Open_ReplacesTheGestureBar_AndHidesTheTabs()
    {
        KeyboardInsets insets = KeyboardInsets.From(SafeArea, 800, new Rect(0, 500, 400, 280));

        Assert.Equal(new Thickness(10, 24, 5, 300), insets.Overlay);
        Assert.Equal(300 - 20 - 65, insets.PagesBelow(65));
    }

    /// <summary>
    /// The strip of suggestions a phone shows above a physical keyboard is lower than the tabs.
    /// </summary>
    [Fact]
    public void LowerThanTheTabs_TakesNothingFromThePages()
    {
        KeyboardInsets insets = KeyboardInsets.From(SafeArea, 800, new Rect(0, 740, 400, 40));

        Assert.Equal(60, insets.Overlay.Bottom);
        Assert.Equal(0, insets.PagesBelow(65));
    }

    [Fact]
    public void BelowTheWindow_TakesNothing()
        => Assert.Equal(SafeArea, KeyboardInsets.From(SafeArea, 800, new Rect(0, 900, 400, 100)).Overlay);
}
