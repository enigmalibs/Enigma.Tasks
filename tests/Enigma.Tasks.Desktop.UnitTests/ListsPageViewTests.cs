using System;
using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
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
    public void ASharedList_SaysSoOnItsCard_AndItsMenuFollowsWhoseItIs()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp anna = new(name: "Anna");
            using TempApp bob = anna.OpenServerAs("Bob");
            await bob.Switcher.UseAsync(DatabaseKind.Remote);
            await anna.Switcher.UseAsync(DatabaseKind.Remote);
            WorkspaceEntry list = await anna.Store.CreateAsync("Groceries");
            await anna.Lists.RefreshAsync();
            Assert.Equal((null, "Rename… | Duplicate | Save as catalog | Share… | Export as JSON… | Export as Markdown… | Delete…"), Read(anna));

            await anna.Store.ShareAsync(list, "Bob");
            await anna.Lists.RefreshAsync();
            await bob.Lists.RefreshAsync();

            Assert.Equal(("Shared with Bob", "Rename… | Duplicate | Save as catalog | Share… | Stop sharing | Export as JSON… | Export as Markdown… | Delete…"), Read(anna));
            Assert.Equal(("Shared by Anna", "Rename… | Duplicate | Save as catalog | Export as JSON… | Export as Markdown… | Leave"), Read(bob));
        });
    }

    [Fact]
    public void TheImportDialogIsTitledForImporting()
        => Assert.Equal("Import a file", Strings.ImportFileTitle);

    /// <summary>
    /// Shows somebody's only list, and reads what its card says about sharing and what its menu offers.
    /// </summary>
    private static (string? Caption, string Menu) Read(TempApp app)
    {
        RecordingInfoBarService infoBar = new();
        ScriptedFilePicker picker = new();
        RecordingShellNavigation shell = new();
        Window window = new()
        {
            Width = 640,
            Height = 480,
            Content = new ListsPageView
            {
                DataContext = new ListsPageViewModel(
                    app.Lists,
                    app.BuildActions(picker, infoBar),
                    new ScriptedContentDialogService(),
                    shell,
                    new PickSession(shell),
                    app.BuildCatalogActions(picker, infoBar)),
            },
        };

        window.Show();

        try
        {
            window.UpdateLayout();
            TextBlock? caption = window.GetVisualDescendants()
                .OfType<TextBlock>()
                .SingleOrDefault(text => text.IsEffectivelyVisible && text.Text?.StartsWith("Shared", StringComparison.Ordinal) == true);
            Button more = window.GetVisualDescendants()
                .OfType<Button>()
                .Single(button => AutomationProperties.GetName(button) == Strings.ListActions);

            // Its entries are only bound to the card once the menu is open.
            MenuFlyout menu = Assert.IsType<MenuFlyout>(more.Flyout);
            menu.ShowAt(more);
            Dispatcher.UIThread.RunJobs();
            string offered = string.Join(" | ", menu.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Header));
            menu.Hide();

            return (caption?.Text, offered);
        }
        finally
        {
            window.Close();
        }
    }

    private static ServiceProvider BuildProvider()
    {
        ServiceCollection services = [];
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        global::Enigma.Tasks.Desktop.App.ConfigureServices(services);

        return services.BuildServiceProvider();
    }
}
