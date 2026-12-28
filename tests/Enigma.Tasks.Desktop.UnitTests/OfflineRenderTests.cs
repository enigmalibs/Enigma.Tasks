using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Icons.Avalonia;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views;
using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The strip that says that the remote database gives no answer, in the real window: where it is, and what its button
/// does.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class OfflineRenderTests : IDisposable
{
    private const string NoNetwork = "The server could not be reached.";

    /// <summary>
    /// A little longer than a server that just failed is left alone.
    /// </summary>
    private static readonly TimeSpan Respite = TimeSpan.FromSeconds(3);

    private readonly ManualTime _time = new();
    private readonly HeadlessAvaloniaFixture _avalonia;
    private readonly TempApp _app;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public OfflineRenderTests(HeadlessAvaloniaFixture avalonia)
    {
        _avalonia = avalonia;
        _app = new TempApp(time: _time);
    }

    private MainWindowViewModel ViewModel => _app.Get<MainWindowViewModel>();

    /// <summary>
    /// Back to English, for the tests that come after.
    /// </summary>
    public void Dispose()
    {
        _avalonia.Run(() => App.ApplyLanguage(new LanguageSwitcher(), AppLanguage.English));
        _app.Dispose();
    }

    /// <summary>
    /// The smallest window there can be, and the one the application opens with.
    /// </summary>
    [Theory]
    [InlineData(AppLanguage.English, 640, 480)]
    [InlineData(AppLanguage.French, 640, 480)]
    [InlineData(AppLanguage.French, 1100, 800)]
    public void Offline_TheWindowSaysSoAndWhy_AndCoversNothing(AppLanguage language, double width, double height)
    {
        _avalonia.RunAsync(async () =>
        {
            MainWindow window = await ShowAsync(language, width, height);
            await GoOfflineAsync(window);
            window.UpdateLayout();

            Rect strip = BoundsIn(window, window.OfflineStrip);
            HashSet<string> shown = [.. ShownTexts.In(window)];
            Assert.True(new Rect(window.ClientSize).Contains(strip), $"The strip at {strip} is outside.");
            Assert.True(strip.Height <= height / 5, $"The strip is {strip.Height} high.");
            Assert.Equal(strip.Bottom, BoundsIn(window, window.PageHost).Top);
            Assert.Equal(strip.Left, BoundsIn(window, window.PageHost).Left);
            Assert.Contains(Messages.Offline(NoNetwork), shown);
            Assert.Contains(Strings.TryAgain, shown);
            Assert.Equal(20, window.OfflineStrip.GetVisualDescendants().OfType<Icon>().Single().Size);
            Assert.Empty(ShownTexts.TooWide(window, window));

            if (language != AppLanguage.English)
            {
                Assert.Empty(ShownTexts.LeftInEnglish(shown, typeof(Strings)));
            }

            // Nobody asked: the strip is enough.
            Assert.Empty(_app.InfoBar.Shown);

            window.Close();
        });
    }

    [Fact]
    public void Online_NothingTakesRoom()
    {
        _avalonia.RunAsync(async () =>
        {
            MainWindow window = await ShowAsync(AppLanguage.English, 640, 480);

            Assert.False(window.OfflineStrip.IsVisible);
            Assert.Equal(0, BoundsIn(window, window.PageHost).Top);

            window.Close();
        });
    }

    [Fact]
    public void TryAgain_SaysWhyWhenItDoesNotWork_AndTheStripIsGoneWhenItDoes()
    {
        _avalonia.RunAsync(async () =>
        {
            MainWindow window = await ShowAsync(AppLanguage.English, 640, 480);
            await GoOfflineAsync(window);

            ClickTryAgain();
            InfoBar bar = await _app.InfoBar.WaitForAsync(1);
            Assert.Equal(("Still offline", NoNetwork, InfoBarSeverity.Warning), (bar.Title, bar.Message, bar.Severity));

            await _app.Server.InsertAsync("New", ListKind.List, new TaskList("New"));
            _app.RemoteRepository.Failure = null;
            _time.Advance(Respite);
            ClickTryAgain();
            await Eventually.IsTrueAsync(() => !window.OfflineStrip.IsVisible, "the strip was hidden");
            Assert.Equal(["New", "Trip"], _app.Lists.Entries.Select(entry => entry.List.Name));
            Assert.Single(_app.InfoBar.Shown);

            window.Close();

            void ClickTryAgain()
            {
                window.UpdateLayout();
                Button button = window.OfflineStrip.GetVisualDescendants().OfType<Button>().Single();
                Point centre = BoundsIn(window, button).Center;
                window.MouseDown(centre, MouseButton.Left);
                window.MouseUp(centre, MouseButton.Left);
            }
        });
    }

    /// <summary>
    /// The arrows of the Lists page read the lists, then the catalogs: one server, one message.
    /// </summary>
    [Fact]
    public void RefreshOnThePage_SaysWhyOnce()
    {
        _avalonia.RunAsync(async () =>
        {
            MainWindow window = await ShowAsync(AppLanguage.English, 640, 480);
            _app.RemoteRepository.Failure = NoNetwork;
            _time.Advance(Respite);

            await _app.Get<ListsPageViewModel>().RefreshCommand.ExecuteAsync(null);

            InfoBar bar = Assert.Single(_app.InfoBar.Shown);
            Assert.Equal(("Still offline", NoNetwork), (bar.Title, bar.Message));
            Assert.Equal("Trip", Assert.Single(_app.Lists.Entries).List.Name);

            window.Close();
        });
    }

    /// <summary>
    /// The window stays when the language changes, and so does the strip.
    /// </summary>
    [Fact]
    public void AnotherLanguage_ChangesTheStripToo()
    {
        _avalonia.RunAsync(async () =>
        {
            MainWindow window = await ShowAsync(AppLanguage.English, 640, 480);
            await GoOfflineAsync(window);

            App.ApplyLanguage(new LanguageSwitcher(), AppLanguage.French);
            ViewModel.ShowLanguage();
            window.UpdateLayout();

            Assert.Superset(
                new HashSet<string> { Messages.Offline(NoNetwork), "Réessayer" },
                ShownTexts.In(window.OfflineStrip).ToHashSet());

            window.Close();
        });
    }

    private async Task<MainWindow> ShowAsync(AppLanguage language, double width, double height)
    {
        App.ApplyLanguage(new LanguageSwitcher(), language);
        await _app.KeepServerListsAsync("Trip");
        MainWindow window = _app.Get<MainWindow>();
        window.DataContext = ViewModel;
        (window.Width, window.Height) = (width, height);
        window.Show();
        await ViewModel.InitializeAsync();
        window.UpdateLayout();

        return window;
    }

    /// <summary>
    /// The server stops answering, and the application finds out by itself.
    /// </summary>
    private async Task GoOfflineAsync(MainWindow window)
    {
        _app.RemoteRepository.Failure = NoNetwork;
        _time.Advance(Respite);
        await _app.Lists.RefreshAsync();
        await Eventually.IsTrueAsync(() => window.OfflineStrip.IsVisible, "the strip was shown");
    }

    private static Rect BoundsIn(Window window, Visual visual)
        => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
}
