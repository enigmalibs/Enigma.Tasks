using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Enigma palette, as the running application resolves it: every colour key in both variants and
/// every brush the views paint with — the proof that Enigma.Avalonia.Mobile is merged.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class PaletteTests(HeadlessAvaloniaFixture fixture)
{
    /// <summary>
    /// The 31 colour keys Enigma.Avalonia.Desktop's Colors.axaml defines in each variant.
    /// </summary>
    private static readonly string[] ColourKeys =
    [
        "EnigmaAccentColor", "EnigmaAccentHoverColor", "EnigmaBackgroundColor", "EnigmaBorderColor",
        "EnigmaBorderSubtleColor", "EnigmaDialogSecondaryBackgroundColor", "EnigmaErrorBackgroundColor",
        "EnigmaErrorBorderColor", "EnigmaErrorColor", "EnigmaForegroundColor", "EnigmaForegroundSecondaryColor",
        "EnigmaForegroundTertiaryColor", "EnigmaHoverColor", "EnigmaInfoBackgroundColor",
        "EnigmaInfoBarMessageForegroundColor", "EnigmaInfoBorderColor", "EnigmaInputBackgroundColor",
        "EnigmaInputBackgroundFocusedColor", "EnigmaInputBackgroundHoverColor", "EnigmaOverlayColor",
        "EnigmaPressedColor", "EnigmaSelectionColor", "EnigmaSuccessBackgroundColor", "EnigmaSuccessBorderColor",
        "EnigmaSuccessColor", "EnigmaSurfaceColor", "EnigmaSurfaceHighColor", "EnigmaSurfaceLowColor",
        "EnigmaWarningBackgroundColor", "EnigmaWarningBorderColor", "EnigmaWarningColor",
    ];

    /// <summary>
    /// Every brush key the application's views and styles paint with.
    /// </summary>
    private static readonly string[] BrushKeys =
    [
        "EnigmaAccentBrush", "EnigmaAccentHoverBrush", "EnigmaBackgroundBrush", "EnigmaBorderBrush",
        "EnigmaBorderSubtleBrush", "EnigmaErrorBrush", "EnigmaForegroundBrush", "EnigmaForegroundSecondaryBrush",
        "EnigmaForegroundTertiaryBrush", "EnigmaOverlayBrush", "EnigmaPressedBrush", "EnigmaSelectionBrush",
        "EnigmaSuccessBrush", "EnigmaSurfaceBrush", "EnigmaSurfaceHighBrush", "EnigmaWarningBackgroundBrush",
        "EnigmaWarningBorderBrush", "EnigmaWarningBrush",
    ];

    public static TheoryData<string> Variants => ["Dark", "Light"];

    [Theory]
    [MemberData(nameof(Variants))]
    public void EveryColourKey_Resolves(string variantName)
    {
        ThemeVariant variant = Variant(variantName);

        fixture.Run(() =>
        {
            Application application = Application.Current!;
            List<string> missing = [];

            foreach (string key in ColourKeys)
            {
                if (!application.TryGetResource(key, variant, out object? value) || value is not Color)
                {
                    missing.Add(key);
                }
            }

            Assert.Empty(missing);
        });
    }

    [Fact]
    public void EveryBrushTheViewsUse_Resolves()
    {
        fixture.Run(() =>
        {
            Application application = Application.Current!;

            Assert.All(BrushKeys, key =>
            {
                Assert.True(application.TryGetResource(key, ThemeVariant.Default, out object? value), key);
                Assert.IsAssignableFrom<ISolidColorBrush>(value);
            }, throwIfEmpty: true);
        });
    }

    /// <summary>
    /// The Android head repeats the background colour in Resources/values*/colors.xml, which cannot
    /// read XAML; this pins the two together.
    /// </summary>
    [Theory]
    [InlineData("Light", "#F7F8FA")]
    [InlineData("Dark", "#1E1F22")]
    public void Background_MatchesTheAndroidHeadsColour(string variantName, string expected)
    {
        fixture.Run(() =>
        {
            Assert.True(Application.Current!.TryGetResource("EnigmaBackgroundColor", Variant(variantName), out object? value));
            Assert.Equal(Color.Parse(expected), Assert.IsType<Color>(value));
        });
    }

    private static ThemeVariant Variant(string name) => name == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
}
