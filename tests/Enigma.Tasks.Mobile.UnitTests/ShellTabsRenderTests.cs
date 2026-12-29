using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The bar at the bottom of the screen, in the real shell: what it shows, and where the back button leads.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellTabsRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(320, 640)]
    [InlineData(360, 800)]
    [InlineData(411, 915)]
    [InlineData(915, 411)]
    public void EveryTab_IsWhollyVisible_AtTheBottom_AndAThumbHitsIt(double width, double height)
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, _) = await ShowAsync(app, width, height);
            TabItem[] tabs = Tabs(window);

            Assert.Equal(["Lists", "Catalogs", "Settings"], tabs.Select(tab => tab.Header));
            Assert.All(tabs, tab =>
            {
                Rect bounds = BoundsIn(window, tab);

                // A third of the width is rounded to a whole pixel, so the last tab can end one further.
                Assert.True(
                    new Rect(window.ClientSize).Inflate(1).Contains(bounds),
                    $"{tab.Header} at {bounds} is outside the window.");
                Assert.True(bounds is { Width: >= 48, Height: >= 48 }, $"{tab.Header} is only {bounds.Size}.");
                Assert.Equal(height, bounds.Bottom);
                TextBlock name = tab.GetVisualDescendants().OfType<TextBlock>().Single(text => Equals(text.Text, tab.Header));
                Assert.True(name.Bounds.Width >= name.DesiredSize.Width, $"{tab.Header} is cut off.");
            }, throwIfEmpty: true);

            window.Close();
        });
    }

    /// <summary>
    /// The status bar, the gesture bar, and a cutout beside a phone held sideways: each is avoided once, by
    /// the page or by the bar.
    /// </summary>
    [Fact]
    public void TheEdgesOfTheScreen_AreAvoidedOnce()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app, 915, 411);

            shell.Tabs.SafeAreaPadding = new Thickness(50, 24, 0, 20);
            window.UpdateLayout();

            Assert.Equal(new Thickness(0, 24, 0, 0), shell.Stack.SafeAreaPadding);
            Assert.Equal(new Point(50, 0), BoundsIn(window, shell.Stack).TopLeft);
            Assert.Equal(411 - 20, BoundsIn(window, Tabs(window)[0]).Bottom);

            Tap(window, ShellTab.Settings);
            Assert.Equal(new Thickness(0, 24, 0, 0), shell.Stack.SafeAreaPadding);

            window.Close();
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void TheBar_UsesTheEnigmaColours(ThemePreference theme)
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            App.ApplyTheme(theme);
            (Window window, ShellView shell) = await ShowAsync(app);
            Border bar = Assert.IsType<Border>(shell.Tabs.TabStrip);
            TabItem[] tabs = Tabs(window);

            Assert.Equal(ColourOf("EnigmaSurfaceBrush"), ColourOf(bar.Background));
            Assert.Equal(ColourOf("EnigmaSurfaceBrush"), ColourOf(shell.Tabs.Background));
            Assert.Equal(ColourOf("EnigmaAccentBrush"), ColourOf(tabs[0].Foreground));
            Assert.Equal(ColourOf("EnigmaForegroundSecondaryBrush"), ColourOf(tabs[1].Foreground));

            window.Close();
            App.ApplyTheme(ThemePreference.System);

            static Color ColourOf(object? brush)
            {
                Application application = Application.Current!;

                return Assert.IsAssignableFrom<ISolidColorBrush>(
                    brush is string key ? application.FindResource(application.ActualThemeVariant, key) : brush).Color;
            }
        });
    }

    /// <summary>
    /// The names are those of Avalonia's templates: with another one, the pages would make no room for the bar.
    /// </summary>
    [Fact]
    public void TheBar_IsFoundInTheTemplates()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);

            Assert.InRange(Assert.IsType<Border>(shell.Tabs.TabStrip).Bounds.Height, 64, 80);

            window.Close();
        });
    }

    /// <summary>
    /// A look at the settings in the middle of a list does not cost the way back to it.
    /// </summary>
    [Fact]
    public void ATap_ShowsTheTabsPage_AndEachTabKeepsItsPlace()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);

            Tap(window, ShellTab.Settings);
            Assert.IsType<SettingsPage>(Shown(shell));

            Tap(window, ShellTab.Catalogs);
            Assert.IsType<CatalogsPageViewModel>(Assert.IsType<OverviewPage>(Shown(shell)).DataContext);

            Tap(window, ShellTab.Lists);
            ListPage checklist = Assert.IsType<ListPage>(Shown(shell));
            Assert.Equal("Liste Judith", checklist.Header);
            Assert.True(checklist.IsEffectivelyVisible);

            window.Close();
        });
    }

    [Fact]
    public void ATapOnTheTabThatIsShown_GoesBackToItsFirstPage()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);

            Tap(window, ShellTab.Lists);
            Settle(window, shell);

            AssertShown<ListsPageViewModel>(shell);

            window.Close();
        });
    }

    /// <summary>
    /// Two taps this close arrive as a double tap.
    /// </summary>
    [Theory]
    [InlineData(ShellTab.Lists, ShellTab.Catalogs)]
    [InlineData(ShellTab.Catalogs, ShellTab.Lists)]
    public void TwoQuickTapsOnAnotherTab_ShowItThenItsFirstPage(ShellTab tab, ShellTab other)
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            shell.Tabs.SelectedIndex = (int)other;

            // The first tap only shows the tab, where it was left.
            Tap(window, tab);
            Settle(window, shell);
            Assert.Equal((tab, 2), (shell.Tabs.SelectedTab, shell.Stack.StackDepth));

            Tap(window, tab);
            Settle(window, shell);
            Assert.Equal((tab, 1), (shell.Tabs.SelectedTab, shell.Stack.StackDepth));
            Assert.True(Shown(shell).IsEffectivelyVisible);
            Assert.Equal(2, shell.Tabs.StackOf(other).StackDepth);

            window.Close();
        });
    }

    [Fact]
    public void Back_ClosesADialog_ThenThePage_ThenTheTab_ThenTheApplication()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.RemoteDatabase);
            Task<string?> prompt = app.Get<IDialogService>().PromptAsync("New list", null, "Create");

            Assert.True(Back(window, shell));
            Assert.Null(await prompt);
            Assert.IsType<RemoteDatabasePage>(Shown(shell));

            Assert.True(Back(window, shell));
            Assert.IsType<SettingsPage>(Shown(shell));

            Assert.True(Back(window, shell));
            Assert.IsType<ListsPageViewModel>(Assert.IsType<OverviewPage>(Shown(shell)).DataContext);

            // Not handled: Android closes the application.
            Assert.False(Back(window, shell));

            window.Close();
        });
    }

    /// <summary>
    /// The list left open belongs to the other database: changed after the switch, it would be saved to the
    /// wrong one.
    /// </summary>
    [Fact]
    public void ChangingTheDatabase_ClosesWhatWasOpenInTheOtherTabs()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            await app.Get<INavigationService>().PushAsync(ShellPage.Lists);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            await app.Get<ChecklistPageViewModel>().AddFromCatalogCommand.ExecuteAsync(null);
            Assert.Equal((3, 2), (shell.Tabs.StackOf(ShellTab.Lists).StackDepth, shell.Tabs.StackOf(ShellTab.Catalogs).StackDepth));

            Tap(window, ShellTab.Settings);
            Assert.Null(await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote));

            Assert.IsType<SettingsPage>(Shown(shell));
            Tap(window, ShellTab.Lists);
            AssertShown<ListsPageViewModel>(shell);
            Tap(window, ShellTab.Catalogs);
            AssertShown<CatalogsPageViewModel>(shell);

            window.Close();
        });
    }

    /// <summary>
    /// Saving a connection can take a while, and what it does at the end concerns its own tab.
    /// </summary>
    [Fact]
    public void GoingBackInATabThatIsNotShown_LeavesTheOthersAlone()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            INavigationService navigation = app.Get<INavigationService>();
            await navigation.PushAsync(ShellPage.RemoteDatabase);
            Tap(window, ShellTab.Lists);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);

            await navigation.GoBackAsync(ShellTab.Settings);

            Assert.IsType<ChecklistPageViewModel>(Assert.IsType<ListPage>(Shown(shell)).DataContext);
            Tap(window, ShellTab.Settings);
            Assert.True(Assert.IsType<SettingsPage>(Shown(shell)).IsEffectivelyVisible);

            window.Close();
        });
    }

    /// <summary>
    /// A stack ignores every request while a page is sliding in. If changing tab stopped the slide halfway,
    /// the tab would never move again.
    /// </summary>
    [Fact]
    public void ATapWhileAPageIsSlidingIn_DoesNotJamItsTab()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            NavigationPage lists = shell.Tabs.StackOf(ShellTab.Lists);

            Task opening = app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            Assert.True(lists.IsNavigating);
            Tap(window, ShellTab.Settings);
            await opening;

            Assert.False(lists.IsNavigating);
            Tap(window, ShellTab.Lists);
            AssertShown<ChecklistPageViewModel>(shell);
            await app.Get<INavigationService>().GoBackAsync(ShellTab.Lists);
            AssertShown<ListsPageViewModel>(shell);

            window.Close();
        });
    }

    /// <summary>
    /// The server is still answering when another page, or another tab, is shown.
    /// </summary>
    [Theory]
    [InlineData(ShellPage.Checklist)]
    [InlineData(ShellPage.Settings)]
    public void LeavingThePage_StopsARefresh_ThatChangesNothingAndSaysNothing(ShellPage next)
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            await app.Server.InsertAsync("there", ListKind.List, new TaskList("There"));
            await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote);
            (Window window, ShellView _) = await ShowAsync(app);
            await app.Server.InsertAsync("later", ListKind.List, new TaskList("Later"));
            app.RemoteRepository.ReadGate = new TaskCompletionSource().Task;

            Task refresh = app.Get<ListsPageViewModel>().RefreshCommand.ExecuteAsync(null);
            Assert.False(refresh.IsCompleted);
            await app.Get<INavigationService>().PushAsync(next);
            await refresh;

            Assert.Equal("There", Assert.Single(app.Get<ListsPageViewModel>().Cards).Name);
            Assert.Empty(app.Get<NotificationService>().Message);
            Assert.Empty(app.Log.Entries);

            window.Close();
        });
    }

    [Fact]
    public void TheSnackbar_IsAboveTheTabs()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            app.Get<INotificationService>().Show("Something happened.");
            window.UpdateLayout();

            Border snackbar = shell.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Snackbar");
            Assert.True(snackbar.IsEffectivelyVisible);
            Assert.Equal(16, BoundsIn(window, Tabs(window)[0]).Top - 1 - BoundsIn(window, snackbar).Bottom);

            window.Close();
        });
    }

    private static async Task<(Window Window, ShellView Shell)> ShowAsync(TempApp app, double width = 400, double height = 800)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = width, Height = height, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();
        window.UpdateLayout();

        return (window, shell);
    }

    private static TabItem[] Tabs(Window window) => [.. window.GetVisualDescendants().OfType<TabItem>()];

    private static void AssertShown<TViewModel>(ShellView shell)
    {
        Page page = Shown(shell);

        Assert.IsType<TViewModel>(page.DataContext);
        Assert.True(page.IsEffectivelyVisible);
    }

    private static Page Shown(ShellView shell) => shell.Stack.NavigationStack[^1];

    private static void Tap(Window window, ShellTab tab)
    {
        window.UpdateLayout();
        Point centre = BoundsIn(window, Tabs(window)[(int)tab]).Center;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    /// <summary>
    /// Presses Android's back button, and waits for the page it closes to have slid out.
    /// </summary>
    /// <returns>Whether the application did something with it.</returns>
    private static bool Back(Window window, ShellView shell)
    {
        RoutedEventArgs pressed = new(TopLevel.BackRequestedEvent);
        window.RaiseEvent(pressed);
        Settle(window, shell);

        return pressed.Handled;
    }

    /// <summary>
    /// Waits for the page sliding in or out to have arrived.
    /// </summary>
    private static void Settle(Window window, ShellView shell)
    {
        UiPump.Until(() => !shell.Stack.IsNavigating);
        window.UpdateLayout();
    }

    private static Rect BoundsIn(Window window, Visual visual)
        => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
}
