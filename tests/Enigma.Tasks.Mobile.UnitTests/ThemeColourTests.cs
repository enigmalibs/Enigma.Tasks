using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.Styling;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The colours and shadows the styles take from a key: one that is not found leaves the control as it was, without
/// a word.
/// </summary>
/// <param name="fixture">The headless Avalonia platform.</param>
[Collection(HeadlessCollection.Name)]
public sealed class ThemeColourTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TextAndSignsOnTheAccent_AreWhite(bool dark)
        => fixture.Run(() =>
        {
            Button button = new() { Classes = { "accent" }, Content = "Create" };
            Window window = Show(button, dark);

            Assert.Equal(Colors.White, ColourOf(button.Foreground));
            Assert.All(
                ["", "PointerOver", "Pressed"],
                state => Assert.Equal(Colors.White, ColourOf(window.FindResource("CheckBoxCheckGlyphForegroundChecked" + state))),
                throwIfEmpty: true);

            window.Close();
        });

    [Theory]
    [InlineData("snackbar", "0 4 16 0 #40000000")]
    [InlineData("dialog", "0 8 32 0 #60000000")]
    public void WhatLiesOverThePage_HasItsShadow(string style, string shadow)
        => fixture.Run(() =>
        {
            Border border = new() { Classes = { style } };
            Window window = Show(border);

            Assert.Equal(BoxShadows.Parse(shadow), border.BoxShadow);

            window.Close();
        });

    [Fact]
    public void WhatFollowsTheFinger_HasItsShadow()
        => fixture.Run(() =>
        {
            // A dragged card holds the card itself; a dragged row is in one.
            Border card = new() { Classes = { "card" } };
            ContentPresenter row = new() { Classes = { "dragged" } };
            Window window = Show(new StackPanel
            {
                Children =
                {
                    new ContentPresenter { Classes = { "dragged" }, Content = card },
                    new Border { Classes = { "card" }, Child = row },
                },
            });

            Assert.Equal(BoxShadows.Parse("0 4 16 0 #40000000"), card.BoxShadow);
            Assert.Equal(BoxShadows.Parse("0 2 12 0 #40000000"), row.BoxShadow);

            window.Close();
        });

    private static Window Show(Control content, bool dark = false)
    {
        Window window = new()
        {
            Width = 320,
            Height = 640,
            Content = content,
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        window.Show();

        return window;
    }

    private static Color ColourOf(object? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
}
