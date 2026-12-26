using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// Holding a list or a catalog and dragging it, with a finger, and what that must leave alone: the tap, the
/// scroll, and the ⋮ button.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ReorderRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void AListThatIsHeldAndDragged_FollowsTheFinger_AndGoesWhereTheLineIs()
    {
        using TempApp app = WithLists("Apples", "Bread", "Cheese", "Dates");

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            Button bread = Body(window, "Bread");

            Finger finger = Finger.Hold(window, bread);
            Assert.Contains("dragged", ContainerOf(bread).Classes);
            Assert.False(Line(window).IsVisible);

            finger.MoveTo(Finger.CentreOf(window, Body(window, "Dates")).Y - 10);
            Assert.Equal(finger.At.Y, Finger.CentreOf(window, bread).Y, 3);
            Assert.True(Line(window).IsVisible);
            Assert.True(ContainerOf(bread).ZIndex > ContainerOf(Body(window, "Dates")).ZIndex);

            // Between the third card and the fourth.
            double line = Line(window).TranslatePoint(new Point(0, 2), window)!.Value.Y;
            Assert.InRange(line, Bottom(window, "Cheese"), Top(window, "Dates"));

            finger.Release();

            Assert.Equal(["Apples", "Cheese", "Bread", "Dates"], Names(app));
            Assert.Equal(Names(app), Shown(window));
            Assert.False(Line(window).IsVisible);
            Assert.DoesNotContain(Containers(window), container => container.Classes.Contains("dragged") || container.ZIndex != 0 || container.RenderTransform is not null);
            Assert.Null(app.Get<IActiveListService>().Current);

            window.Close();
        });
    }

    [Theory]
    [InlineData("Dates", "Apples", -30, "Dates Apples Bread Cheese")]
    [InlineData("Apples", "Dates", 30, "Bread Cheese Dates Apples")]
    [InlineData("Bread", "Bread", 20, "Apples Bread Cheese Dates")]
    public void TheEnds_AndTheOldPlace_CanBeDroppedOn(string dragged, string onto, double past, string expected)
    {
        using TempApp app = WithLists("Apples", "Bread", "Cheese", "Dates");

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);

            Finger finger = Finger.Hold(window, Body(window, dragged));
            finger.MoveTo(Finger.CentreOf(window, Body(window, onto)).Y + past);
            finger.Release();

            Assert.Equal(expected.Split(' '), Names(app));
            Assert.Null(app.Get<IActiveListService>().Current);

            window.Close();
        });
    }

    [Fact]
    public void ACatalog_IsDraggedToo()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);
        app.AddCatalog(CatalogsPageViewModelTests.Picnic);

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            Finger.Settle(window);

            Finger finger = Finger.Hold(window, Body(window, "Picnic"));
            finger.MoveTo(Top(window, "Holidays"));
            finger.Release();

            Assert.Equal(["Picnic", "Holidays"], app.Get<IActiveCatalogService>().Entries.Select(entry => entry.List.Name));
            Assert.Null(app.Get<IActiveCatalogService>().Current);

            window.Close();
        });
    }

    [Fact]
    public void ATap_StillOpensTheList()
    {
        using TempApp app = WithLists("Apples", "Bread");

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);

            Finger.Press(window, Finger.CentreOf(window, Body(window, "Bread"))).Release();

            Assert.Equal("Bread", app.Get<IActiveListService>().Current?.List.Name);

            window.Close();
        });
    }

    [Fact]
    public void ASwipe_StillScrolls_EvenWhenTheFingerThenRests()
    {
        using TempApp app = WithLists(Many);

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);

            Finger finger = Finger.Press(window, new Point(150, 600));
            finger.MoveTo(400);
            double scrolled = Scroller(window).Offset.Y;
            Assert.InRange(scrolled, 150, 200);

            finger.Wait();
            Assert.DoesNotContain(Containers(window), container => container.Classes.Contains("dragged"));
            finger.MoveTo(300);
            Assert.True(Scroller(window).Offset.Y > scrolled);
            finger.Release();

            Assert.Equal(Many, Names(app));

            window.Close();
        });
    }

    [Fact]
    public void HoldingTheMenuButton_DragsNothing()
    {
        using TempApp app = WithLists("Apples", "Bread");

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            Button menu = window.GetVisualDescendants()
                .OfType<Button>()
                .Single(button => AutomationProperties.GetName(button) == "Actions for Apples");

            Finger finger = Finger.Hold(window, menu);

            Assert.DoesNotContain(Containers(window), container => container.Classes.Contains("dragged"));
            finger.Release();
            Assert.Equal(["Apples", "Bread"], Names(app));

            window.Close();
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADragThatIsTakenAway_PutsTheCardBack(bool byAnotherPage)
    {
        using TempApp app = WithLists("Apples", "Bread", "Cheese");

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            Finger finger = Finger.Hold(window, Body(window, "Apples"));
            finger.MoveTo(Bottom(window, "Cheese"));
            Assert.True(Line(window).IsVisible);

            if (byAnotherPage)
            {
                ShellView shell = Assert.IsType<ShellView>(window.Content);
                shell.Tabs.SelectedTab = ShellTab.Settings;
                Finger.Settle(window);
                finger.Release();
                shell.Tabs.SelectedTab = ShellTab.Lists;
                Finger.Settle(window);
            }
            else
            {
                finger.Cancel();
            }

            Assert.Equal(["Apples", "Bread", "Cheese"], Names(app));
            Assert.Equal(Names(app), Shown(window));
            Assert.False(Line(window).IsVisible);
            Assert.DoesNotContain(Containers(window), container => container.RenderTransform is not null);

            window.Close();
        });
    }

    [Fact]
    public void NearTheBottom_ThePageScrolls_SoThatACardReachesTheEndOfALongList()
    {
        using TempApp app = WithLists(Many);

        fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            ScrollViewer scroller = Scroller(window);
            Finger finger = Finger.Hold(window, Body(window, Many[0]));
            Assert.Equal(0, scroller.Offset.Y);

            finger.MoveTo(scroller.TranslatePoint(new Point(0, scroller.Bounds.Height - 4), window)!.Value.Y);
            finger.WaitUntil(() => scroller.Offset.Y >= scroller.Extent.Height - scroller.Viewport.Height);

            // The card is past the end of the list, where only the page may cut it off.
            Assert.DoesNotContain(
                ContainerOf(Body(window, Many[0])).GetSelfAndVisualAncestors().TakeWhile(visual => visual is not ScrollContentPresenter),
                visual => visual.ClipToBounds);

            finger.Release();

            Assert.Equal([.. Many.Skip(1), Many[0]], Names(app));

            window.Close();
        });
    }

    private static string[] Many { get; } = [.. Enumerable.Range(1, 15).Select(number => $"List {number:00}")];

    private static TempApp WithLists(params string[] names)
    {
        TempApp app = new();

        foreach (string name in names)
        {
            app.AddList($$"""{ "schemaVersion": 1, "name": "{{name}}", "categories": [] }""");
        }

        return app;
    }

    private static async Task<Window> ShowAsync(TempApp app)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = 400, Height = 800, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();
        Finger.Settle(window);

        return window;
    }

    private static IEnumerable<string> Names(TempApp app)
        => app.Get<IActiveListService>().Entries.Select(entry => entry.List.Name);

    private static IEnumerable<string> Shown(Window window)
        => Bodies(window)
            .OrderBy(body => body.TranslatePoint(default, window)!.Value.Y)
            .Select(body => ((ListCardViewModel)body.DataContext!).Name);

    private static IEnumerable<Button> Bodies(Window window)
        => window.GetVisualDescendants()
            .OfType<Button>()
            .Where(button => button.Classes.Contains("cardbody") && button.IsEffectivelyVisible);

    private static Button Body(Window window, string name)
        => Bodies(window).Single(body => body.DataContext switch
        {
            ListCardViewModel list => list.Name == name,
            CatalogCardViewModel catalog => catalog.Name == name,
            _ => false,
        });

    private static Control ContainerOf(Button body)
        => body.GetVisualAncestors().OfType<Control>().First(control => ItemsControl.ItemsControlFromItemContainer(control) is not null);

    private static IEnumerable<Control> Containers(Window window) => Bodies(window).Select(ContainerOf);

    private static double Top(Window window, string name) => Body(window, name).TranslatePoint(default, window)!.Value.Y;

    private static double Bottom(Window window, string name)
        => Top(window, name) + Body(window, name).Bounds.Height;

    private static ReorderArea Area(Window window)
        => window.GetVisualDescendants().OfType<ReorderArea>().Single(area => area.IsEffectivelyVisible);

    private static Border Line(Window window)
        => Area(window).Children.OfType<Border>().Single();

    private static ScrollViewer Scroller(Window window)
        => Area(window).Children.OfType<ScrollViewer>().Single();
}
