using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The colours the styles take from a key: one that is not found leaves the control as it was, without a word.
/// </summary>
/// <param name="avalonia">The headless Avalonia platform.</param>
[Collection(HeadlessCollection.Name)]
public sealed class ThemeColourTests(HeadlessAvaloniaFixture avalonia)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TextOnTheAccent_IsWhite(bool dark)
        => avalonia.Run(() =>
        {
            Button button = new() { Classes = { "accent" }, Content = "New list" };
            Window window = new() { Content = button, RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light };
            window.Show();

            Assert.Equal(Colors.White, Assert.IsAssignableFrom<ISolidColorBrush>(button.Foreground).Color);

            window.Close();
        });
}
