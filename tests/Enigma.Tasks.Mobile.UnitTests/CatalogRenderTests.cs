using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The catalog screens as a phone shows them: the Lists page's top bar, the Catalogs page and the
/// catalog editor, rendered off-screen in the real shell.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CatalogRenderTests(HeadlessAvaloniaFixture fixture)
{
    /// <summary>
    /// The Lists page's top bar, the same as the Catalogs page's: Import · + · Refresh, each with a name a
    /// screen reader can say.
    /// </summary>
    [Fact]
    public void ListsTopBar_HasTheSameButtonsAsTheCatalogsOne()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);

            StackPanel bar = shell.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "CommandBar");
            Button[] buttons = [.. bar.Children.OfType<Button>().Where(button => button.IsVisible)];
            ListsPageViewModel lists = app.Get<ListsPageViewModel>();

            Assert.Equal(["ImportButton", "NewListButton", "RefreshButton"], buttons.Select(button => button.Name));
            Assert.Equal(["Import lists", "New list", "Refresh"], buttons.Select(AutomationProperties.GetName));
            Assert.Same(lists.ImportCommand, buttons[0].Command);
            Assert.Same(lists.RefreshCommand, buttons[2].Command);

            window.Close();
        });
    }

    [Fact]
    public void CatalogsPage_WithNoCatalog_ShowsTheEmptyState()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            window.UpdateLayout();

            OverviewPage page = Assert.IsType<OverviewPage>(shell.Stack.NavigationStack[^1]);
            Assert.Equal("Catalogs", page.Header);
            Assert.Contains(VisibleTexts(page), text => text == "No catalogs yet");
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && Equals(button.Content, "New catalog"));
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && Equals(button.Content, "Import from a file"));

            window.Close();
        });
    }

    [Fact]
    public void CatalogsPage_ShowsOneCardPerCatalog_WithItsItemCountAndANamedMenu()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);
        app.AddCatalog(CatalogsPageViewModelTests.Picnic);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            window.UpdateLayout();

            OverviewPage page = Assert.IsType<OverviewPage>(shell.Stack.NavigationStack[^1]);
            string?[] texts = [.. VisibleTexts(page)];

            Assert.Contains("Holidays", texts);
            Assert.Contains("3 items", texts);
            Assert.Contains("Picnic", texts);
            Assert.Contains("1 item", texts);
            Assert.DoesNotContain("No catalogs yet", texts);
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => AutomationProperties.GetName(button) == "Actions for Holidays");

            window.Close();
        });
    }

    /// <summary>
    /// The editor is the Checklist page's edit mode with nothing to tick: no checkbox, no progress,
    /// and every row's menu and trash, every card's button to add an item, showing from the start.
    /// </summary>
    [Fact]
    public void CatalogEditor_ShowsRowsWithoutACheckbox_AndItsEditingControlsFromTheStart()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ListPage page) = await OpenHolidaysAsync(app);

            Assert.Equal("Holidays", page.Header);
            Assert.DoesNotContain(page.GetVisualDescendants().OfType<CheckBox>(), box => box.IsEffectivelyVisible);
            Assert.DoesNotContain(page.GetVisualDescendants().OfType<ProgressBar>(), bar => bar.IsEffectivelyVisible);
            Assert.Equal(["Passport", "Socks", "Shirts"], page.GetVisualDescendants().OfType<TextBlock>()
                .Where(text => text.Classes.Contains("catalogitem") && text.IsEffectivelyVisible)
                .Select(text => text.Text));
            Assert.Equal(["Add an item to Papers", "Add an item to Clothes"], page.GetVisualDescendants().OfType<Button>()
                .Where(button => button.IsEffectivelyVisible && button.DataContext is CategoryCardViewModel card && button.Command == card.AddItemCommand)
                .Select(AutomationProperties.GetName));
            Assert.Empty(page.GetVisualDescendants().OfType<TextBox>());
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Actions for Socks");
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Delete Socks");
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Actions for Clothes");

            window.Close();
        });
    }

    /// <summary>
    /// The view is the checklist's, so its menus must leave out what only makes sense for a list.
    /// </summary>
    [Fact]
    public void CatalogMenus_OfferNothingAboutTicksOrOtherCatalogs()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            window.UpdateLayout();
            Assert.Equal(
                ["Rename", "Duplicate", "Share…", "Export as JSON", "Move up", "Move down", "Delete"],
                OfferedBy("Actions for Holidays"));

            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            window.UpdateLayout();
            Assert.Equal(["Rename the catalog", "Export as JSON"], OfferedBy("More actions"));
            Assert.Equal(["Rename", "Move up", "Move down", "Delete"], OfferedBy("Actions for Clothes"));

            window.Close();

            IEnumerable<object?> OfferedBy(string name)
            {
                Button button = shell.GetVisualDescendants().OfType<Button>()
                    .Single(button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == name);
                MenuFlyout menu = Assert.IsType<MenuFlyout>(button.Flyout);
                menu.ShowAt(button);
                window.UpdateLayout();
                object?[] offered = [.. menu.Items.OfType<MenuItem>().Where(entry => entry.IsVisible).Select(entry => entry.Header)];
                menu.Hide();

                return offered;
            }
        });
    }

    private static async Task<(Window Window, ShellView Shell)> ShowAsync(TempApp app)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = 400, Height = 800, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();
        window.UpdateLayout();

        return (window, shell);
    }

    private static async Task<(Window Window, ListPage Page)> OpenHolidaysAsync(TempApp app)
    {
        (Window window, ShellView shell) = await ShowAsync(app);
        await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
        await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
        window.UpdateLayout();

        NavigationPage root = shell.Stack;
        Assert.Equal(2, root.StackDepth);

        return (window, Assert.IsType<ListPage>(root.NavigationStack[^1]));
    }

    private static IEnumerable<string?> VisibleTexts(Visual page)
        => page.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text);
}
