using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What the library page's toolbar actually says and shows.
/// </summary>
/// <remarks>
/// A label and a glyph declared in XAML are invisible to every other kind of test here: the
/// ViewModel never sees them, the compiler cannot check that a button kept the right one, and
/// <see cref="Icon"/> paints nothing rather than throwing when its <c>Kind</c> is wrong. Resolving
/// the page and reading the button back is the only place a regression shows up.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class ListsPageViewTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public ListsPageViewTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void TheImportButtonSaysImportAndCarriesAnImportGlyph()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = BuildProvider();

            ListsPageView view = provider.GetRequiredService<ListsPageView>();
            view.DataContext = provider.GetRequiredService<ListsPageViewModel>();

            Window window = new()
            {
                Content = view,
                Width = 640,
                Height = 480,
            };

            window.Show();

            try
            {
                window.UpdateLayout();

                Button button = window.GetVisualDescendants()
                    .OfType<Button>()
                    .Single(candidate =>
                        AutomationProperties.GetName(candidate) == Strings.ImportFile);

                // The words the user reads, and the word a screen reader announces, are the same
                // string — that is the whole point of keeping them in Strings.
                Assert.Equal("Import a file…", Strings.ImportFile);
                Assert.Equal(Strings.ImportFile, ToolTip.GetTip(button));

                Icon icon = Assert.IsType<Icon>(button.Content);
                Assert.Equal(PhosphorIcon.TrayArrowDown, icon.Kind);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void TheImportDialogIsTitledForImporting()
        => Assert.Equal("Import a file", Strings.ImportFileTitle);

    private static ServiceProvider BuildProvider()
    {
        ServiceCollection services = [];
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        global::Enigma.Tasks.Desktop.App.ConfigureServices(services);

        return services.BuildServiceProvider();
    }
}
