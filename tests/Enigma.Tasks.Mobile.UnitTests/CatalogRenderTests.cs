using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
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
/// The catalog screens as a phone shows them: the Lists page's way in, the Catalogs page and the
/// catalog editor, rendered off-screen in the real shell.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CatalogRenderTests(HeadlessAvaloniaFixture fixture)
{
    /// <summary>
    /// The Lists page's top bar: + · Refresh · ⋮, each with a name a screen reader can say, and the rest in
    /// the ⋮ menu, each entry bound to the page's command.
    /// </summary>
    [Fact]
    public void ListsTopBar_ReachesTheCatalogsTheImportAndTheSettingsFromItsMenu()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);

            StackPanel bar = shell.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "CommandBar");
            Button[] buttons = [.. bar.Children.OfType<Button>()];

            Assert.Equal(["NewListButton", "RefreshButton", "MoreButton"], buttons.Select(button => button.Name));
            Assert.Equal(["New list", "Refresh", "More actions"], buttons.Select(AutomationProperties.GetName));
            ListsPageViewModel lists = app.Get<ListsPageViewModel>();
            Assert.Same(lists.RefreshCommand, buttons[1].Command);

            // Opened as a tap opens it: the entries take the button's data context only then.
            MenuFlyout menu = Assert.IsType<MenuFlyout>(buttons[2].Flyout);
            menu.ShowAt(buttons[2]);
            window.UpdateLayout();
            MenuItem[] entries = [.. menu.Items.OfType<MenuItem>()];
            Assert.Equal(["Catalogs", "Import lists", "Settings"], entries.Select(entry => entry.Header));
            Assert.Same(lists.CatalogsCommand, entries[0].Command);
            Assert.Same(lists.ImportCommand, entries[1].Command);
            Assert.Same(lists.SettingsCommand, entries[2].Command);
            menu.Hide();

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
            await app.Get<ListsPageViewModel>().CatalogsCommand.ExecuteAsync(null);
            window.UpdateLayout();

            CatalogsPage page = Assert.IsType<CatalogsPage>(Root(shell).NavigationStack[^1]);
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
            await app.Get<ListsPageViewModel>().CatalogsCommand.ExecuteAsync(null);
            window.UpdateLayout();

            CatalogsPage page = Assert.IsType<CatalogsPage>(Root(shell).NavigationStack[^1]);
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
    /// and every row's menu and trash, every card's quick add, showing from the start.
    /// </summary>
    [Fact]
    public void CatalogEditor_ShowsRowsWithoutACheckbox_AndItsEditingControlsFromTheStart()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, CatalogPage page) = await OpenHolidaysAsync(app);

            Assert.Equal("Holidays", page.Header);
            Assert.Empty(page.GetVisualDescendants().OfType<CheckBox>());
            Assert.Empty(page.GetVisualDescendants().OfType<ProgressBar>());
            Assert.Equal(["Passport", "Socks", "Shirts"], page.GetVisualDescendants().OfType<TextBlock>()
                .Where(text => text.Classes.Contains("catalogitem") && text.IsEffectivelyVisible)
                .Select(text => text.Text));
            Assert.Equal(2, page.GetVisualDescendants().OfType<TextBox>().Count(box => box.Classes.Contains("quickadd") && box.IsEffectivelyVisible));
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Actions for Socks");
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Delete Socks");
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && AutomationProperties.GetName(button) == "Actions for Clothes");

            window.Close();
        });
    }

    /// <summary>
    /// The FEATURE-055A behaviour on the catalog editor: tap "+" the way a finger does, and the item
    /// goes in with the cursor still in the box.
    /// </summary>
    [Fact]
    public void CatalogEditor_TappingPlus_AddsTheItemAndKeepsTheFocusInTheBox()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, CatalogPage page) = await OpenHolidaysAsync(app);
            CategoryCardViewModel clothes = app.Get<CatalogPageViewModel>().Categories[1];
            TextBox box = page.GetVisualDescendants().OfType<TextBox>().Where(text => text.Classes.Contains("quickadd")).ElementAt(1);
            Button plus = ((Panel)box.Parent!).Children.OfType<Button>().Single();

            box.Focus();
            window.KeyTextInput("Jumper");
            Point centre = plus.TranslatePoint(new Point(plus.Bounds.Width / 2, plus.Bounds.Height / 2), window)!.Value;
            window.MouseDown(centre, MouseButton.Left);
            window.MouseUp(centre, MouseButton.Left);
            window.UpdateLayout();

            Assert.Equal("Jumper", clothes.Items[^1].Text);
            Assert.Equal(string.Empty, box.Text);
            Assert.Same(box, window.FocusManager!.GetFocusedElement());

            window.Close();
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

    private static async Task<(Window Window, CatalogPage Page)> OpenHolidaysAsync(TempApp app)
    {
        (Window window, ShellView shell) = await ShowAsync(app);
        await app.Get<ListsPageViewModel>().CatalogsCommand.ExecuteAsync(null);
        await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
        window.UpdateLayout();

        ShellNavigationPage root = Root(shell);
        Assert.Equal(3, root.StackDepth);

        return (window, Assert.IsType<CatalogPage>(root.NavigationStack[^1]));
    }

    private static ShellNavigationPage Root(ShellView shell) => (ShellNavigationPage)shell.NavigationHost.Page!;

    private static IEnumerable<string?> VisibleTexts(Visual page)
        => page.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text);
}
