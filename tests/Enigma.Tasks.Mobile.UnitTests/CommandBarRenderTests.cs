using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The buttons of each page's navigation bar, on phones held upright. The navigation page gives them half
/// its width and cuts off the rest without a word: a button too many is there, and cannot be tapped.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CommandBarRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(411)]
    public void EveryButton_IsWhollyVisible_OnAPhoneHeldUpright(double width)
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            ShellView shell = App.CreateShell(app.Services);
            Window window = new() { Width = width, Height = 800, Content = shell };
            window.Show();
            await app.Get<ShellViewModel>().InitializeAsync();
            ListsPageViewModel lists = app.Get<ListsPageViewModel>();

            AssertButtonsAreVisible<ListsPageViewModel>(window, 3);

            await lists.Cards[0].OpenCommand.ExecuteAsync(null);
            AssertButtonsAreVisible<ChecklistPageViewModel>(window, 2);

            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            AssertButtonsAreVisible<CatalogsPageViewModel>(window, 3);

            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            AssertButtonsAreVisible<CatalogPageViewModel>(window, 1);

            window.Close();
        });
    }

    private static void AssertButtonsAreVisible<TPage>(Window window, int count)
    {
        window.UpdateLayout();

        StackPanel bar = window.GetVisualDescendants()
            .OfType<StackPanel>()
            .Single(panel => panel.Name == "CommandBar" && panel.IsEffectivelyVisible && panel.DataContext is TPage);
        ContentPresenter presenter = bar.GetVisualAncestors()
            .OfType<ContentPresenter>()
            .Single(ancestor => ancestor.Name == "PART_TopCommandBar");
        Rect room = BoundsIn(window, presenter).Intersect(new Rect(window.ClientSize));
        Button[] buttons = [.. bar.Children.OfType<Button>()];

        Assert.All(buttons, button => Assert.True(
            room.Contains(BoundsIn(window, button)),
            $"{typeof(TPage).Name}: \"{AutomationProperties.GetName(button)}\" at {BoundsIn(window, button)} is cut off by {room}."));
        Assert.Equal(count, buttons.Length);
    }

    private static Rect BoundsIn(Window window, Visual visual)
        => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
}
