using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// A shared list on the Lists page and a shared catalog on the Catalogs page, in the real shell: what the card
/// says, and what its menu offers to its owner and to the other person.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SharedListRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(ThemePreference.Light, "#1E1F22")]
    [InlineData(ThemePreference.Dark, "#BCBEC4")]
    public void TheCard_SaysWhoHasTheList_AndItsMenuFollowsWhoseItIs(ThemePreference theme, string foreground)
    {
        fixture.RunAsync(async () =>
        {
            App.ApplyTheme(theme);
            (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync();
            using TempApp annaScope = anna;
            using TempApp bobScope = bob;
            await anna.Get<IListActions>().ShareAsync(anna.Get<IActiveListService>().Entries.Single(), "Bob");

            Assert.Equal(
                ("Shared with Bob", "Rename | Duplicate | Save as catalog | Share… | Stop sharing | Export as JSON | Move up | Move down | Delete"),
                await ReadAsync(anna, foreground));
            Assert.Equal(
                ("Shared by Anna", "Rename | Duplicate | Save as catalog | Export as JSON | Move up | Move down | Leave"),
                await ReadAsync(bob, foreground));

            App.ApplyTheme(ThemePreference.System);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light, "#1E1F22")]
    [InlineData(ThemePreference.Dark, "#BCBEC4")]
    public void TheCatalogsCard_SaysWhoHasIt_AndItsMenuFollowsWhoseItIs(ThemePreference theme, string foreground)
    {
        fixture.RunAsync(async () =>
        {
            App.ApplyTheme(theme);
            (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync();
            using TempApp annaScope = anna;
            using TempApp bobScope = bob;
            WorkspaceEntry catalog = (await anna.Get<ICatalogActions>().CreateAsync("Holidays"))!;
            Assert.Equal(
                (null, "Rename | Duplicate | Share… | Export as JSON | Move up | Move down | Delete"),
                await ReadCatalogAsync(anna, foreground));

            await anna.Get<ICatalogActions>().ShareAsync(catalog, "Bob");

            Assert.Equal(
                ("Shared with Bob", "Rename | Duplicate | Share… | Stop sharing | Export as JSON | Move up | Move down | Delete"),
                await ReadCatalogAsync(anna, foreground));
            Assert.Equal(
                ("Shared by Anna", "Rename | Duplicate | Export as JSON | Move up | Move down | Leave"),
                await ReadCatalogAsync(bob, foreground));

            App.ApplyTheme(ThemePreference.System);
        });
    }

    /// <summary>
    /// The chooser a new list starts from, on the phone of the person a catalog is shared with.
    /// </summary>
    [Fact]
    public void TheChooser_ShowsWhoSharedACatalog()
    {
        fixture.RunAsync(async () =>
        {
            (TempApp anna, TempApp bob) = await TempApp.StartSharedAsync();
            using TempApp annaScope = anna;
            using TempApp bobScope = bob;
            WorkspaceEntry catalog = (await anna.Get<ICatalogActions>().CreateAsync("Holidays"))!;
            await anna.Get<ICatalogActions>().ShareAsync(catalog, "Bob");

            (Window window, ShellView shell) = await ShowAsync(bob);
            await bob.Get<ListsPageViewModel>().NewListFromCatalogCommand.ExecuteAsync(null);
            window.UpdateLayout();
            ChooseCatalogPage page = Assert.IsType<ChooseCatalogPage>(shell.Stack.NavigationStack[^1]);

            TextBlock caption = Assert.IsType<TextBlock>(FindCaption(page));
            Assert.Equal("Shared by Anna", caption.Text);
            Assert.True(caption.Bounds.Width > 60);
            window.Close();
        });
    }

    private static async Task<(string? Caption, string Menu)> ReadCatalogAsync(TempApp app, string foreground)
    {
        (Window window, ShellView shell) = await ShowAsync(app);
        await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
        window.UpdateLayout();
        OverviewPage page = Assert.IsType<OverviewPage>(shell.Stack.NavigationStack[^1]);
        Assert.Equal(Color.Parse(foreground), Assert.IsAssignableFrom<ISolidColorBrush>(page.Foreground).Color);

        StackPanel bar = shell.GetVisualDescendants()
            .OfType<StackPanel>()
            .Single(panel => panel.Name == "CommandBar" && panel.IsEffectivelyVisible && panel.DataContext is CatalogsPageViewModel);
        Assert.Equal(
            ["Import catalogs", "New catalog", "Refresh"],
            bar.Children.OfType<Button>().Where(button => button.IsVisible).Select(AutomationProperties.GetName));
        Assert.Same(app.Get<CatalogsPageViewModel>().RefreshCommand, bar.Children.OfType<Button>().Last().Command);

        string? caption = FindCaption(page)?.Text;
        string offered = ReadMenu(page, "Actions for Holidays");
        window.Close();

        return (caption, offered);
    }

    private static async Task<(Window Window, ShellView Shell)> ShowAsync(TempApp app)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = 400, Height = 800, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();
        await app.Get<ShellViewModel>().RefreshAsync();
        window.UpdateLayout();

        return (window, shell);
    }

    private static TextBlock? FindCaption(Visual page)
        => page.GetVisualDescendants()
            .OfType<TextBlock>()
            .SingleOrDefault(text => text.IsEffectivelyVisible && text.Text?.StartsWith("Shared", StringComparison.Ordinal) == true);

    /// <summary>
    /// Opens a card's menu, whose entries are only bound to the card then, and reads what it offers.
    /// </summary>
    private static string ReadMenu(Visual page, string name)
    {
        Button more = page.GetVisualDescendants()
            .OfType<Button>()
            .Single(button => AutomationProperties.GetName(button) == name);
        MenuFlyout menu = Assert.IsType<MenuFlyout>(more.Flyout);
        menu.ShowAt(more);
        Dispatcher.UIThread.RunJobs();
        string offered = string.Join(" | ", menu.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Header));
        menu.Hide();

        return offered;
    }

    private static async Task<(string? Caption, string Menu)> ReadAsync(TempApp app, string foreground)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = 400, Height = 800, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();
        window.UpdateLayout();
        OverviewPage page = Assert.IsType<OverviewPage>(shell.Stack.NavigationStack[^1]);
        Assert.Equal(Color.Parse(foreground), Assert.IsAssignableFrom<ISolidColorBrush>(page.Foreground).Color);

        TextBlock caption = Assert.IsType<TextBlock>(FindCaption(page));
        ProgressBar progress = Assert.Single(page.GetVisualDescendants().OfType<ProgressBar>());
        Assert.True(Top(caption) >= Top(progress) + progress.Bounds.Height);
        Assert.True(caption.Bounds.Width > 60);

        string offered = ReadMenu(page, "Actions for Groceries");
        window.Close();

        return (caption.Text, offered);

        double Top(Visual visual) => visual.TranslatePoint(default, page)!.Value.Y;
    }
}
