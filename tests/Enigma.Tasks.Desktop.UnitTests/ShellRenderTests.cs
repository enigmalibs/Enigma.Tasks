using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// Builds the real window on a headless Avalonia platform.
/// </summary>
/// <remarks>
/// These are the tests that catch a theme key that does not resolve, a control template that
/// never applied, or a window that lays out perfectly and paints nothing — none of which the
/// compiler or the XAML compiler can see.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class ShellRenderTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public ShellRenderTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void TheApplicationMergesTheEnigmaTheme()
    {
        _avalonia.Run(() =>
        {
            Application application = Application.Current!;

            foreach (string key in (string[])
                [
                    "EnigmaBackgroundBrush",
                    "EnigmaSurfaceBrush",
                    "EnigmaBorderSubtleBrush",
                    "EnigmaForegroundBrush",
                    "EnigmaForegroundSecondaryBrush",
                    "EnigmaForegroundTertiaryBrush",
                    "EnigmaAccentBrush",
                    "EnigmaAccentHoverBrush",
                    "EnigmaHoverBrush",
                    "EnigmaPressedBrush",
                    "EnigmaWarningBackgroundBrush",
                    "EnigmaWarningBorderBrush",
                    "EnigmaWarningBrush",
                ])
            {
                Assert.True(
                    application.TryFindResource(key, application.ActualThemeVariant, out object? brush),
                    key + " must resolve");
                Assert.IsAssignableFrom<IBrush>(brush);
            }
        });
    }

    [Fact]
    public void TheThemeBrushesResolveInBothVariants()
    {
        _avalonia.Run(() =>
        {
            Application application = Application.Current!;
            ThemeVariant original = application.RequestedThemeVariant ?? ThemeVariant.Default;

            try
            {
                foreach (ThemeVariant variant in (ThemeVariant[])[ThemeVariant.Dark, ThemeVariant.Light])
                {
                    application.RequestedThemeVariant = variant;

                    Assert.True(
                        application.TryFindResource("EnigmaBackgroundBrush", variant, out object? brush),
                        $"EnigmaBackgroundBrush must resolve under {variant}");
                    Assert.NotNull(brush);
                }
            }
            finally
            {
                application.RequestedThemeVariant = original;
            }
        });
    }

    [Fact]
    public void TheWindowShowsTheRailAndPaintsAFrame()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = AppContainer.Build();

            MainWindow window = provider.GetRequiredService<MainWindow>();
            window.DataContext = provider.GetRequiredService<MainWindowViewModel>();
            INavigationService navigation = provider.GetRequiredService<INavigationService>();

            // Navigation reports its failures rather than throwing them, so a page that cannot be
            // built would otherwise show up here only as an empty content area.
            string? failure = null;
            navigation.NavigationFailed += (_, e) => failure = e.Phase + ": " + e.Exception;

            provider.GetRequiredService<IShellNavigation>().Start(ShellPage.Lists);

            window.Width = 1100;
            window.Height = 800;
            window.Show();

            try
            {
                // Selecting a rail item starts an asynchronous navigation; the page is on screen
                // once the dispatcher has run it, not when the setter returns.
                UiPump.Until(() => navigation.CurrentPage is not null);
                Assert.True(failure is null, failure);

                using Bitmap frame = Render(window);

                Assert.True(frame.PixelSize.Width > 0 && frame.PixelSize.Height > 0);
                Assert.NotNull(window.HostDialog);
                Assert.NotNull(window.HostOverlay);
                Assert.NotNull(window.HostInfoBar);

                // The page the rail selected was actually built and put on screen.
                Assert.IsType<ListsPageView>(navigation.CurrentPage);
            }
            finally
            {
                window.Close();
            }
        });
    }

    /// <summary>
    /// The rail of Enigma.TextEditor. The name an entry no longer shows is its tooltip, and what a screen reader says.
    /// </summary>
    [Fact]
    public void TheRail_IsNarrow_WithIconsAndNoText()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = AppContainer.Build();
            MainWindow window = provider.GetRequiredService<MainWindow>();
            window.DataContext = provider.GetRequiredService<MainWindowViewModel>();
            window.Show();

            try
            {
                window.UpdateLayout();
                NavigationView rail = window.FindControl<NavigationView>("Rail")!;
                Assert.Equal(44, rail.Bounds.Width);

                NavigationItem[] items = [.. rail.GetVisualDescendants().OfType<NavigationItem>().OrderBy(Top)];
                Assert.Equal(["Lists", "Catalogs", "Settings"], items.Select(item => item.Header));
                Assert.True(Top(items[1]) < rail.Bounds.Height / 2, "The pages are at the top.");
                Assert.True(Top(items[2]) > rail.Bounds.Height / 2, "The settings are at the bottom.");

                Assert.All(items, item =>
                {
                    Assert.Empty(item.GetVisualDescendants().OfType<TextBlock>());
                    Assert.Equal(20, Assert.Single(item.GetVisualDescendants().OfType<PathIcon>()).Bounds.Width);
                    Assert.Equal(item.Header, ToolTip.GetTip(item));
                    Assert.Equal(item.Header, AutomationProperties.GetName(item));
                });

                double Top(NavigationItem item) => item.TranslatePoint(default, rail)!.Value.Y;
            }
            finally
            {
                window.Close();
            }
        });
    }

    /// <summary>
    /// The pick page is not in the rail, so leaving it must work even for the entry it was reached from.
    /// </summary>
    [Fact]
    public void ThePickPage_OpensFromOutsideTheRail_AndGoesBack()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = AppContainer.Build();
            INavigationService navigation = provider.GetRequiredService<INavigationService>();
            IShellNavigation shell = provider.GetRequiredService<IShellNavigation>();
            IPickSession picking = provider.GetRequiredService<IPickSession>();
            string? failure = null;
            navigation.NavigationFailed += (_, e) => failure = e.Phase + ": " + e.Exception;

            shell.Start(ShellPage.Lists);
            UiPump.Until(() => navigation.CurrentPage is ListsPageView);

            for (int visit = 0; visit < 2; visit++)
            {
                picking.StartNewList(ShellPage.Lists);
                UiPump.Until(() => navigation.CurrentPage is PickItemsPageView);
                Assert.IsType<PickItemsPageView>(navigation.CurrentPage);

                picking.Cancel();
                UiPump.Until(() => navigation.CurrentPage is ListsPageView);
                Assert.IsType<ListsPageView>(navigation.CurrentPage);
            }

            Assert.True(failure is null, failure);
        });
    }

    /// <summary>
    /// The form outlives its page: what was typed there and never saved must not wait for the next visit.
    /// </summary>
    [Fact]
    public void LeavingTheSettingsPage_ForgetsWhatWasTyped()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = AppContainer.Build();
            INavigationService navigation = provider.GetRequiredService<INavigationService>();
            IShellNavigation shell = provider.GetRequiredService<IShellNavigation>();
            DatabaseViewModel form = provider.GetRequiredService<SettingsPageViewModel>().Database;

            shell.Start(ShellPage.Settings);
            UiPump.Until(() => navigation.CurrentPage is SettingsPageView);
            form.ConnectionText = "postgres://u:hunter2@h/d";
            Assert.Equal("hunter2", form.Password);

            shell.GoTo(ShellPage.Lists);
            UiPump.Until(() => navigation.CurrentPage is ListsPageView);
            Assert.Equal(("", ""), (form.ConnectionText, form.Password));

            shell.GoTo(ShellPage.Settings);
            UiPump.Until(() => navigation.CurrentPage is SettingsPageView);
            Assert.Equal(("", ""), (form.ConnectionText, form.Password));
        });
    }

    /// <summary>
    /// Drives the headless render timer until the window hands back a frame.
    /// </summary>
    /// <param name="window">The window to render.</param>
    /// <returns>The captured frame.</returns>
    /// <remarks>
    /// The headless renderer draws on its own timer, so the first capture after <c>Show</c> is
    /// routinely still empty. Ticking and re-capturing is what makes this deterministic rather
    /// than a race the test usually wins.
    /// </remarks>
    private static Bitmap Render(Window window)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            Dispatcher.UIThread.RunJobs(DispatcherPriority.Loaded);
            window.Measure(new Size(window.Width, window.Height));
            window.Arrange(new Rect(0, 0, window.Width, window.Height));
            window.UpdateLayout();
            window.InvalidateVisual();

            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(4);
            Dispatcher.UIThread.RunJobs();

            if (window.CaptureRenderedFrame() is { } frame)
            {
                return frame;
            }
        }

        throw new InvalidOperationException("The window produced no rendered frame.");
    }
}
