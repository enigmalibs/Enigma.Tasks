using System.Linq;
using System.Threading.Tasks;
using Avalonia;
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
/// Building a list from a catalog in the real shell: the "+" menu, a picker row tapped the way a
/// finger taps it, and the navigation stack the flow leaves behind.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class NewListFromCatalogRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void PlusMenu_OffersAnEmptyListOrOneFromACatalog()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            ListsPageViewModel lists = app.Get<ListsPageViewModel>();

            Button plus = shell.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "NewListButton");
            MenuFlyout menu = Assert.IsType<MenuFlyout>(plus.Flyout);

            // Opened as a tap opens it: the entries take the button's data context only then.
            menu.ShowAt(plus);
            window.UpdateLayout();
            MenuItem[] entries = [.. menu.Items.OfType<MenuItem>()];

            Assert.Equal(["Empty list", "From a catalog…"], entries.Select(entry => entry.Header));
            Assert.Same(lists.NewListCommand, entries[0].Command);
            Assert.Same(lists.NewListFromCatalogCommand, entries[1].Command);

            menu.Hide();

            window.Close();
        });
    }

    /// <summary>
    /// A tap anywhere on a picker row — on its label, far from the box — toggles it.
    /// </summary>
    [Fact]
    public void APickerRow_TogglesOnATapAnywhereOnIt()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, PickItemsPage page) = await OpenPickerAsync(app);
            PickItemViewModel socks = app.Get<PickItemsPageViewModel>().Categories[1].Items[0];
            CheckBox row = page.GetVisualDescendants().OfType<CheckBox>().Single(box => box.DataContext == socks);
            Point farEnd = row.TranslatePoint(new Point(row.Bounds.Width - 12, row.Bounds.Height / 2), window)!.Value;

            window.MouseDown(farEnd, MouseButton.Left);
            window.MouseUp(farEnd, MouseButton.Left);
            window.UpdateLayout();

            Assert.True(socks.IsSelected);
            Assert.True(page.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ConfirmButton").IsEffectivelyEnabled);

            window.Close();
        });
    }

    /// <summary>
    /// Create leaves Lists → Checklist on the stack — the chooser and the picker are gone — so Back
    /// from the new list returns to the Lists page.
    /// </summary>
    [Fact]
    public void Create_LeavesTheChecklistDirectlyAboveTheLists_AndBackReturnsToThem()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, PickItemsPage page) = await OpenPickerAsync(app);
            ShellNavigationPage root = (ShellNavigationPage)((ShellView)window.Content!).NavigationHost.Page!;
            Assert.Equal(3, root.StackDepth);
            Button create = page.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ConfirmButton");
            Assert.False(create.IsEffectivelyEnabled);

            app.Get<PickItemsPageViewModel>().Categories[0].Items[0].IsSelected = true;
            await app.Get<PickItemsPageViewModel>().ConfirmCommand.ExecuteAsync(null);
            window.UpdateLayout();

            Assert.Equal(2, root.StackDepth);
            Assert.IsType<ListsPage>(root.NavigationStack[0]);
            ChecklistPage checklist = Assert.IsType<ChecklistPage>(root.NavigationStack[1]);
            Assert.Equal("Holidays", checklist.Header);

            await app.Get<INavigationService>().GoBackAsync();
            window.UpdateLayout();

            Assert.Equal(1, root.StackDepth);
            Assert.Equal(["Holidays"], app.Get<ListsPageViewModel>().Cards.Select(card => card.Name));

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

    private static async Task<(Window Window, PickItemsPage Page)> OpenPickerAsync(TempApp app)
    {
        (Window window, ShellView shell) = await ShowAsync(app);
        await app.Get<ListsPageViewModel>().NewListFromCatalogCommand.ExecuteAsync(null);
        await app.Get<ChooseCatalogPageViewModel>().Cards[0].ChooseCommand.ExecuteAsync(null);
        window.UpdateLayout();

        ShellNavigationPage root = (ShellNavigationPage)shell.NavigationHost.Page!;
        Assert.IsType<ChooseCatalogPage>(root.NavigationStack[1]);

        return (window, Assert.IsType<PickItemsPage>(root.NavigationStack[^1]));
    }
}
