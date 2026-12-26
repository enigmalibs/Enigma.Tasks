using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// Holding a category or an item and dragging it, with a finger, on an open list and on an open catalog.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ReorderCategoriesRenderTests(HeadlessAvaloniaFixture fixture)
{
    private const string Shopping = """
        {
          "schemaVersion": 1,
          "name": "Shopping",
          "categories": [
            { "name": "Food", "items": [ { "text": "Bread" }, { "text": "Milk" }, { "text": "Eggs" } ] },
            { "name": "Empty", "items": [] },
            { "name": "Tools", "items": [ { "text": "Hammer" }, { "text": "Saw" } ] },
            { "name": "Folded", "items": [ { "text": "Rope" } ] }
          ]
        }
        """;

    [Fact]
    public void TheLastCategoryOfALongList_GoesToTheTopInOneGesture()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ChecklistPageViewModel page) = await OpenListAsync(app);
            CategoryCardViewModel last = page.Categories[^1];
            string[] before = [.. page.Categories.Select(card => card.Name)];
            window.Scroller.Offset = new Vector(0, 100_000);
            Finger.Settle(window);
            Assert.True(window.Scroller.Offset.Y > 1000);

            Finger finger = Finger.Hold(window, Grip(window, last));

            // Down to the headings, with the one that is held still under the finger, and at its place.
            Assert.All(page.Categories, card => Assert.False(card.ShowsItems), throwIfEmpty: true);
            Assert.Equal(finger.At.Y, Finger.CentreOf(window, Grip(window, last)).Y, 1);
            Assert.False(window.DropLine.IsVisible);

            Control first = Grip(window, page.Categories[0]);
            double top = window.Scroller.TranslatePoint(default, window)!.Value.Y;
            finger.MoveTo(top + 5);
            finger.WaitUntil(() => first.TranslatePoint(default, window)!.Value.Y > top);
            finger.Wait();
            Assert.InRange(first.TranslatePoint(default, window)!.Value.Y, top, top + 60);
            finger.Release();

            Assert.Equal([before[^1], .. before[..^1]], page.Categories.Select(card => card.Name));
            Assert.Equal(page.Categories.Select(card => card.Name), app.Get<IActiveListService>().Current!.List.Categories.Select(category => category.Name));
            Assert.All(page.Categories, card => Assert.True(card.ShowsItems), throwIfEmpty: true);
            Assert.Empty(app.Get<ISettingsService>().Current.CollapsedCategories);
            Assert.False(window.IsDragging);

            window.Close();
        });
    }

    [Fact]
    public void ACategoryDroppedInTheMiddle_IsStillUnderTheFinger_OnceTheCardsAreOpen()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ChecklistPageViewModel page) = await OpenListAsync(app);
            CategoryCardViewModel first = page.Categories[0];

            Finger finger = Finger.Hold(window, Grip(window, first));
            finger.MoveTo(Finger.CentreOf(window, Grip(window, page.Categories[4])).Y + 20);
            finger.Release();

            Assert.Same(first, page.Categories[4]);
            Assert.True(window.Scroller.Offset.Y > 1000);
            Assert.Equal(finger.At.Y, Finger.CentreOf(window, Grip(window, first)).Y, 1);

            window.Close();
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACategoryThatStaysWhereItWas_LeavesThePageWhereItWas(bool cancelled)
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ChecklistPageViewModel page) = await OpenListAsync(app);
            string[] before = [.. page.Categories.Select(card => card.Name)];
            Button heading = Grip(window, page.Categories[3]);
            heading.BringIntoView();
            Finger.Settle(window);
            double scrolled = window.Scroller.Offset.Y;
            Assert.True(scrolled > 300);

            Finger finger = Finger.Hold(window, heading);
            Assert.True(window.Scroller.Offset.Y < scrolled);

            if (cancelled)
            {
                finger.MoveTo(finger.At.Y - 200);
                finger.Cancel();
            }
            else
            {
                finger.Release();
            }

            Assert.Equal(before, page.Categories.Select(card => card.Name));
            Assert.Equal(scrolled, window.Scroller.Offset.Y, 1);
            Assert.Equal(new Thickness(16, 12, 16, 96), Assert.IsType<StackPanel>(window.Scroller.Content).Margin);
            Assert.All(page.Categories, card => Assert.True(card.ShowsItems), throwIfEmpty: true);

            window.Close();
        });
    }

    [Theory]
    [InlineData("Eggs", "Bread", -10, "Eggs Bread Milk | | Hammer Saw | Rope")]
    [InlineData("Bread", "Milk", 10, "Milk Bread Eggs | | Hammer Saw | Rope")]
    [InlineData("Bread", "Saw", -10, "Milk Eggs | | Hammer Bread Saw | Rope")]
    [InlineData("Saw", "Empty", 10, "Bread Milk Eggs | Saw | Hammer | Rope")]
    [InlineData("Bread", "Folded", 0, "Milk Eggs | | Hammer Saw | Rope Bread")]
    [InlineData("Bread", "Folded", -15, "Milk Eggs | | Hammer Saw | Rope Bread")]
    [InlineData("Milk", "Milk", 10, "Bread Milk Eggs | | Hammer Saw | Rope")]
    public void AnItem_GoesWhereItIsDropped_InItsCategoryOrAnother(string dragged, string onto, double past, string expected)
    {
        using TempApp app = new();
        app.AddList(Shopping);

        fixture.RunAsync(async () =>
        {
            (Window window, ChecklistPageViewModel page) = await OpenListAsync(app);
            page.ToggleCollapsed(page.Categories[3]);
            Finger.Settle(window);

            Finger finger = Finger.Hold(window, Grip(window, dragged));
            Assert.True(page.Categories[0].ShowsItems);
            finger.MoveTo(Finger.CentreOf(window, Grip(window, onto)).Y + past);

            // A row leaves its card, which must not cut it off.
            Assert.DoesNotContain(
                Grip(window, dragged).ItemContainer.GetSelfAndVisualAncestors().TakeWhile(visual => visual is not ScrollContentPresenter),
                visual => visual.ClipToBounds);

            finger.Release();

            Assert.Equal(expected, Items(page.Categories));
            Assert.True(page.Categories[3].IsCollapsed);
            Assert.DoesNotContain(page.Categories.SelectMany(card => card.Items), row => row.IsDone);

            window.Close();
        });
    }

    [Fact]
    public void OutOfEditMode_NothingIsDragged_AndASlowTapIsStillATap()
    {
        using TempApp app = new();
        app.AddList(Shopping);

        fixture.RunAsync(async () =>
        {
            (Window window, ChecklistPageViewModel page) = await OpenListAsync(app);
            page.IsEditing = false;
            Finger.Settle(window);

            Finger finger = Finger.Hold(window, Grip(window, "Milk"));
            Assert.False(window.IsDragging);
            finger.Release();
            Assert.True(page.Categories[0].Items[1].IsDone);

            finger = Finger.Hold(window, Grip(window, "Food"));
            Assert.False(window.IsDragging);
            finger.Release();
            Assert.True(page.Categories[0].IsCollapsed);

            window.Close();
        });
    }

    [Fact]
    public void ACatalogsCategoriesAndItems_AreDraggedToo()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            Window window = await app.ShowAsync();
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            Finger.Settle(window);
            CatalogPageViewModel page = app.Get<CatalogPageViewModel>();

            Finger finger = Finger.Hold(window, Grip(window, "Shirts"));
            finger.MoveTo(Finger.CentreOf(window, Grip(window, "Passport")).Y - 10);
            finger.Release();
            Assert.Equal("Shirts Passport | Socks", Items(page.Categories));

            finger = Finger.Hold(window, Grip(window, "Clothes"));
            finger.MoveTo(Finger.CentreOf(window, Grip(window, "Papers")).Y - 20);
            finger.Release();
            Assert.Equal(["Clothes", "Papers"], page.Categories.Select(card => card.Name));
            Assert.Equal("Socks | Shirts Passport", Items(page.Categories));

            window.Close();
        });
    }

    private static async Task<(Window Window, ChecklistPageViewModel Page)> OpenListAsync(TempApp app)
    {
        Window window = await app.ShowAsync();
        await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
        ChecklistPageViewModel page = app.Get<ChecklistPageViewModel>();
        page.IsEditing = true;
        Finger.Settle(window);

        return (window, page);
    }

    private static string Items(IEnumerable<CategoryCardViewModel> categories)
        => string.Join(" | ", categories.Select(card => string.Join(" ", card.Items.Select(row => row.Text)))).Replace("|  |", "| |", StringComparison.Ordinal);

    private static Button Grip(Window window, CategoryCardViewModel category)
        => window.GetVisualDescendants()
            .OfType<Button>()
            .Single(button => button.Command == category.ToggleCollapsedCommand && button.IsEffectivelyVisible);

    /// <summary>
    /// Finds what is held to drag a category or an item: its heading, or its row without the buttons.
    /// </summary>
    private static Control Grip(Window window, string name)
        => window.GetVisualDescendants()
            .OfType<Control>()
            .Single(control => control.IsEffectivelyVisible && control switch
            {
                Button { DataContext: CategoryCardViewModel card } button => button.Command == card.ToggleCollapsedCommand && card.Name == name,
                CheckBox { DataContext: ItemRowViewModel row } => row.Text == name,
                Border { DataContext: ItemRowViewModel row } border => border.Child is TextBlock && ReorderArea.GetIsGrip(border) && row.Text == name,
                _ => false,
            });
}
