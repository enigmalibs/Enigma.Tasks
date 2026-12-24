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
/// Save as catalog and Add from a catalog… in the real shell: where the entries sit, the locked
/// "in the list" row, and the Checklist page the flow returns to.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class AddFromCatalogRenderTests(HeadlessAvaloniaFixture fixture)
{
    private const string Rome = """
        { "schemaVersion": 1, "name": "Rome", "categories": [ { "name": "Clothes", "items": [ { "text": "Socks" } ] } ] }
        """;

    [Fact]
    public void Menus_OfferSaveAsCatalogAfterDuplicate_AndAddFromACatalogOnTheChecklist()
    {
        using TempApp app = new();
        app.AddList(Rome);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);

            Button cardMenu = shell.GetVisualDescendants().OfType<Button>().Single(button => AutomationProperties.GetName(button) == "Actions for Rome");
            Assert.Equal(
                ["Rename", "Duplicate", "Save as catalog", "Share…", "Export as JSON", "Delete"],
                OpenedHeaders(cardMenu, window));
            Assert.Same(app.Get<ListsPageViewModel>().Cards[0].SaveAsCatalogCommand, Entry(cardMenu, "Save as catalog").Command);
            ((MenuFlyout)cardMenu.Flyout!).Hide();

            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            window.UpdateLayout();
            ChecklistPage checklist = Assert.IsType<ChecklistPage>(Root(shell).NavigationStack[^1]);
            Button pageMenu = checklist.GetVisualDescendants().OfType<Button>()
                .Concat(shell.GetVisualDescendants().OfType<Button>())
                .First(button => AutomationProperties.GetName(button) == "More actions" && button.Flyout is not null);

            Assert.Contains("Add from a catalog…", OpenedHeaders(pageMenu, window));
            Assert.Same(app.Get<ChecklistPageViewModel>().AddFromCatalogCommand, Entry(pageMenu, "Add from a catalog…").Command);
            ((MenuFlyout)pageMenu.Flyout!).Hide();

            window.Close();
        });
    }

    /// <summary>
    /// The item the list already holds shows ticked, greyed and captioned "in the list"; a tap on it
    /// changes nothing. Add then returns to the very Checklist page the flow started from.
    /// </summary>
    [Fact]
    public void TheInTheListRow_CannotBeToggled_AndAddReturnsToTheChecklistPage()
    {
        using TempApp app = new();
        app.AddList(Rome);
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            window.UpdateLayout();
            ShellNavigationPage root = Root(shell);
            ChecklistPage checklist = Assert.IsType<ChecklistPage>(root.NavigationStack[^1]);

            await app.Get<ChecklistPageViewModel>().AddFromCatalogCommand.ExecuteAsync(null);
            await app.Get<ChooseCatalogPageViewModel>().Cards[0].ChooseCommand.ExecuteAsync(null);
            window.UpdateLayout();
            PickItemsPage picker = Assert.IsType<PickItemsPage>(root.NavigationStack[^1]);
            Assert.Equal("Add to Rome", picker.Header);
            Assert.False(picker.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "NameBox").IsEffectivelyVisible);

            PickItemViewModel socks = app.Get<PickItemsPageViewModel>().Categories[1].Items[0];
            CheckBox row = picker.GetVisualDescendants().OfType<CheckBox>().Single(box => box.DataContext == socks);
            Assert.True(row.IsChecked);
            Assert.False(row.IsEffectivelyEnabled);
            Assert.Contains(row.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "in the list" && text.IsEffectivelyVisible);

            Point centre = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;
            window.MouseDown(centre, MouseButton.Left);
            window.MouseUp(centre, MouseButton.Left);
            window.UpdateLayout();
            Assert.True(socks.IsSelected);
            Assert.True(row.IsChecked);
            Assert.Equal(0, app.Get<PickItemsPageViewModel>().SelectedCount);

            app.Get<PickItemsPageViewModel>().Categories[0].Items[0].IsSelected = true;
            await app.Get<PickItemsPageViewModel>().ConfirmCommand.ExecuteAsync(null);
            window.UpdateLayout();

            Assert.Equal(2, root.StackDepth);
            Assert.Same(checklist, root.NavigationStack[1]);
            Assert.Contains(checklist.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Passport");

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

    private static ShellNavigationPage Root(ShellView shell) => (ShellNavigationPage)shell.NavigationHost.Page!;

    /// <summary>
    /// Opens a button's menu as a tap does — its entries take the button's data context only then —
    /// and reads the entries' headers in order.
    /// </summary>
    private static object?[] OpenedHeaders(Button button, Window window)
    {
        MenuFlyout menu = Assert.IsType<MenuFlyout>(button.Flyout);
        menu.ShowAt(button);
        window.UpdateLayout();

        return [.. menu.Items.OfType<MenuItem>().Where(entry => entry.IsVisible).Select(entry => entry.Header)];
    }

    private static MenuItem Entry(Button button, string header)
        => ((MenuFlyout)button.Flyout!).Items.OfType<MenuItem>().Single(entry => Equals(entry.Header, header));
}
