using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Icons.Avalonia;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The icon scale: the four sizes resolve, and every icon on a page takes one of them.
/// </summary>
/// <remarks>
/// This exists because an unresolved <c>{StaticResource}</c> is <em>silent</em>. Avalonia does not
/// throw and does not fail the build for it: the property simply keeps its default, so a typo'd
/// key leaves an icon at <see cref="Icon"/>'s own 16-pixel default and every other test still
/// passes. Resolving the views — which is all `CompositionRootTests` does — proves nothing about
/// the sizes they render at.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class IconScaleTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public IconScaleTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void TheScaleResolvesToTheDocumentedSizes()
    {
        _avalonia.Run(() =>
        {
            Application application = Application.Current!;

            foreach ((string key, double expected) in ((string, double)[])
                [
                    ("IconSizeSmall", 16d),
                    ("IconSizeMedium", 20d),
                    ("IconSizeLarge", 24d),
                    ("IconSizeEmptyState", 48d),
                    ("IconButtonSize", 36d),
                ])
            {
                Assert.True(
                    application.TryFindResource(key, application.ActualThemeVariant, out object? size),
                    key + " must resolve");

                Assert.Equal(expected, Assert.IsType<double>(size));
            }
        });
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void EveryIconOnAPageTakesAScaleSize(string page, double[] expected)
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = BuildProvider();

            Control view = page switch
            {
                nameof(ChecklistPageView) => provider.GetRequiredService<ChecklistPageView>(),
                nameof(ListsPageView) => provider.GetRequiredService<ListsPageView>(),
                nameof(CatalogsPageView) => provider.GetRequiredService<CatalogsPageView>(),
                _ => provider.GetRequiredService<SettingsPageView>(),
            };

            // The window is the narrowest one the shell allows. A page that only fits at 1100 is
            // a page that does not fit, and the bigger targets are exactly what could break that.
            Window window = new()
            {
                Content = view,
                Width = 640,
                Height = 480,
            };

            window.Show();

            try
            {
                // Templates are what realise a settings card's content, and nothing is realised
                // until the tree has been through a layout pass.
                window.UpdateLayout();

                double[] sizes = window.GetVisualDescendants()
                    .OfType<Icon>()
                    .Select(icon => icon.Size)
                    .Order()
                    .ToArray();

                Assert.Equal(expected, sizes);
            }
            finally
            {
                window.Close();
            }
        });
    }

    /// <summary>
    /// Gets each page and the sizes of the icons it declares, smallest first.
    /// </summary>
    /// <remarks>
    /// Only the icons the page itself declares are counted: the ones inside an
    /// <see cref="ItemsControl"/>'s item template — a list card's overflow menu, a row's move and
    /// delete buttons — are realised only once there is something to show, and both pages are
    /// resolved here against an empty workspace.
    /// </remarks>
    public static TheoryData<string, double[]> Pages => new()
    {
        // The empty-state glyph, then the back arrow, the six header commands and the edit toggle.
        { nameof(ChecklistPageView), [20, 20, 20, 20, 20, 20, 20, 20, 48] },

        // The "+" beside the New list label, the four toolbar commands, the empty-state glyph.
        { nameof(ListsPageView), [16, 20, 20, 20, 20, 48] },

        // The "+" beside the New catalog label, the refresh and import commands and the empty-state glyph; then
        // the editor beneath, which is the checklist page.
        { nameof(CatalogsPageView), [16, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 48, 48] },

        // The two that sit beside a label, for the backup; the settings cards' own icons are geometry.
        { nameof(SettingsPageView), [16, 16] },
    };

    private static ServiceProvider BuildProvider()
    {
        ServiceCollection services = [];
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        global::Enigma.Tasks.Desktop.App.ConfigureServices(services);

        return services.BuildServiceProvider();
    }
}
