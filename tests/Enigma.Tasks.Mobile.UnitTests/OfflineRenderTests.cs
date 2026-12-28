using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The strip that says that the remote database gives no answer, in the real shell: where it is, and what its button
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
    private readonly HeadlessAvaloniaFixture _fixture;
    private readonly TempApp _app;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="fixture">The headless platform.</param>
    public OfflineRenderTests(HeadlessAvaloniaFixture fixture)
    {
        _fixture = fixture;
        _app = new TempApp(services => services.AddSingleton<TimeProvider>(_time));
    }

    private ShellViewModel Shell => _app.Get<ShellViewModel>();

    private ListsPageViewModel Lists => _app.Get<ListsPageViewModel>();

    /// <summary>
    /// Back to English, for the tests that come after.
    /// </summary>
    public void Dispose()
    {
        _fixture.Run(() => App.ApplyLanguage(new LanguageSwitcher(), AppLanguage.English));
        _app.Dispose();
    }

    /// <summary>
    /// The narrowest phone, a common one, and one held sideways, where there is the least height.
    /// </summary>
    [Theory]
    [InlineData(AppLanguage.English, 320, 640)]
    [InlineData(AppLanguage.French, 320, 640)]
    [InlineData(AppLanguage.French, 411, 915)]
    [InlineData(AppLanguage.French, 915, 411)]
    public void EveryPageThatShowsLists_SaysSo_AndCoversNothing(AppLanguage language, double width, double height)
    {
        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(language, width, height);
            INavigationService navigation = _app.Get<INavigationService>();
            _app.RemoteRepository.Failure = NoNetwork;
            _time.Advance(Respite);
            await Shell.RefreshAsync();
            await Eventually.IsTrueAsync(() => Strip(window) is not null, "the strip was shown");

            Check("Lists");
            await Lists.Cards[0].OpenCommand.ExecuteAsync(null);
            Check("The open list");
            await navigation.PushAsync(ShellPage.Catalogs);
            Check("Catalogs");
            await _app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            Check("The open catalog");
            await navigation.PushAsync(ShellPage.Lists);
            await Lists.NewListFromCatalogCommand.ExecuteAsync(null);
            Check("Choosing a catalog");
            await _app.Get<ChooseCatalogPageViewModel>().Cards[0].ChooseCommand.ExecuteAsync(null);
            Check("Picking items");

            await navigation.PushAsync(ShellPage.Settings);
            window.UpdateLayout();
            Assert.Null(Strip(window));

            window.Close();

            void Check(string page)
            {
                window.UpdateLayout();
                Border strip = Assert.IsType<Border>(Strip(window));
                Rect bounds = BoundsIn(window, strip);
                Button button = strip.GetVisualDescendants().OfType<Button>().Single();
                Grid content = Assert.IsType<Grid>(strip.FindAncestorOfType<OfflineStrip>()!.Parent);
                HashSet<string> shown = [.. ShownTexts.In(window)];

                Assert.True(new Rect(window.ClientSize).Contains(bounds), $"{page}: the strip at {bounds} is outside.");
                Assert.True(bounds.Height <= height / 5, $"{page}: the strip is {bounds.Height} high.");
                Assert.True(button.Bounds is { Width: >= 48, Height: >= 48 }, $"{page}: the button is {button.Bounds.Size}.");
                Assert.Contains(Strings.Offline, shown);
                Assert.Contains(Strings.TryAgain, shown);
                Assert.All(
                    content.Children.Where(child => child is not OfflineStrip && child.IsVisible),
                    child => Assert.True(BoundsIn(window, child).Top >= bounds.Bottom, $"{page}: {child} is covered."),
                    throwIfEmpty: true);
                Assert.Equal(string.Empty, string.Join(Environment.NewLine, ShownTexts.TooWide(window, window)));

                if (language != AppLanguage.English)
                {
                    Assert.Empty(ShownTexts.LeftInEnglish(shown, typeof(Strings)));
                }
            }
        });
    }

    [Fact]
    public void Online_NothingTakesRoom()
    {
        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(AppLanguage.English, 320, 640);

            Assert.Null(Strip(window));
            OfflineStrip strip = window.GetVisualDescendants().OfType<OfflineStrip>().First();
            Assert.Equal(0, strip.Bounds.Height);

            window.Close();
        });
    }

    [Fact]
    public void TryAgain_SaysWhyWhenItDoesNotWork_AndTheStripIsGoneWhenItDoes()
    {
        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(AppLanguage.English, 320, 640);
            _app.RemoteRepository.Failure = NoNetwork;
            _time.Advance(Respite);
            await Shell.RefreshAsync();
            await Eventually.IsTrueAsync(() => Strip(window) is not null, "the strip was shown");

            // Coming back from the background says nothing: the strip does.
            Assert.False(Shell.Notifications.IsVisible);

            TapTryAgain();
            await Eventually.IsTrueAsync(() => Shell.Notifications.IsVisible, "the reason was given");
            Assert.Equal("Still offline: " + NoNetwork, Shell.Notifications.Message);
            Shell.Notifications.DismissCommand.Execute(null);

            await _app.Server.InsertAsync("New", ListKind.List, new TaskList("New"));
            _app.RemoteRepository.Failure = null;
            _time.Advance(Respite);
            TapTryAgain();
            await Eventually.IsTrueAsync(() => Strip(window) is null, "the strip was hidden");
            Assert.Equal(["New", "Trip"], Lists.Cards.Select(card => card.Name));
            Assert.False(Shell.Notifications.IsVisible);

            window.Close();

            void TapTryAgain()
            {
                window.UpdateLayout();
                Button button = Strip(window)!.GetVisualDescendants().OfType<Button>().Single();
                Point centre = BoundsIn(window, button).Center;
                window.MouseDown(centre, MouseButton.Left);
                window.MouseUp(centre, MouseButton.Left);
            }
        });
    }

    /// <summary>
    /// The arrows of the Lists page and of the Catalogs page.
    /// </summary>
    [Fact]
    public void Refresh_SaysWhyTheServerDoesNotAnswer()
    {
        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(AppLanguage.English, 320, 640);
            _app.RemoteRepository.Failure = NoNetwork;
            _time.Advance(Respite);

            await Lists.RefreshCommand.ExecuteAsync(null);
            Assert.Equal("Still offline: " + NoNetwork, Shell.Notifications.Message);
            Assert.Equal("Trip", Assert.Single(Lists.Cards).Name);

            Shell.Notifications.Show("Something else");
            await _app.Get<CatalogsPageViewModel>().RefreshCommand.ExecuteAsync(null);
            Assert.Equal("Still offline: " + NoNetwork, Shell.Notifications.Message);

            window.Close();
        });
    }

    private async Task<Window> ShowAsync(AppLanguage language, double width, double height)
    {
        TaskList holidays = new("Holidays");
        ListOperations operations = _app.Get<ListOperations>();
        operations.AddCategory(holidays, "Habits");
        operations.AddItem(holidays, "Habits", "Pull");
        await _app.Server.InsertAsync("holidays", ListKind.Catalog, holidays);
        await _app.KeepServerListsAsync("Trip");
        await _app.Get<ISettingsService>().UpdateAsync(settings => settings with { Language = language });
        App.ApplyLanguage(new LanguageSwitcher(), language);
        Window window = new() { Width = width, Height = height, Content = App.CreateShell(_app.Services) };
        window.Show();
        await Shell.InitializeAsync();
        await Eventually.IsTrueAsync(() => _app.RemoteRepository.Calls >= 4, "the server was read");
        window.UpdateLayout();

        return window;
    }

    /// <summary>
    /// The strip of the page on screen, when it is shown.
    /// </summary>
    private static Border? Strip(Window window)
        => window.GetVisualDescendants()
            .OfType<OfflineStrip>()
            .Where(strip => strip.IsEffectivelyVisible)
            .Select(strip => strip.GetVisualDescendants().OfType<Border>().First())
            .SingleOrDefault(border => border.IsVisible);

    private static Rect BoundsIn(Window window, Visual visual)
        => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
}
