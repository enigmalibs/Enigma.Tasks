using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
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
/// Adding an item the way a finger does: a tap on the category's button, a name typed in the popup, and
/// the keyboard's Done.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class AddItemRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void OnTheLastCategoryOfALongList_TheItemIsAddedToIt()
    {
        using TempApp app = new();
        app.AddList(TestLists.ReadJudithJson());

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            app.Get<ChecklistPageViewModel>().IsEditing = true;

            TapAndType(app, window, shell, app.Get<ChecklistPageViewModel>().Categories[^1], "Bonnet");

            window.Close();
        });
    }

    [Fact]
    public void OnACatalog_TheItemIsAddedToTheCategory()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);

            TapAndType(app, window, shell, app.Get<CatalogPageViewModel>().Categories[^1], "Jumper");

            window.Close();
        });
    }

    private static void TapAndType(TempApp app, Window window, ShellView shell, CategoryCardViewModel category, string name)
    {
        Settle(window);
        int before = category.Items.Count;
        Button add = shell.GetVisualDescendants()
            .OfType<Button>()
            .Single(button => button.Command == category.AddItemCommand && button.IsEffectivelyVisible);
        Assert.Equal($"Add an item to {category.Name}", AutomationProperties.GetName(add));
        Assert.True(add.Bounds.Height >= 48);

        add.BringIntoView();
        Settle(window);
        Point centre = add.TranslatePoint(new Point(add.Bounds.Width / 2, add.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Settle(window);

        DialogService dialog = app.Get<DialogService>();
        Assert.True(dialog.IsOpen);

        // Typed blind: the popup's box has the focus without being tapped.
        window.KeyTextInput(name);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Settle(window);

        Assert.False(dialog.IsOpen);
        Assert.Equal((before + 1, name), (category.Items.Count, category.Items[^1].Text));
    }

    private static async Task<(Window Window, ShellView Shell)> ShowAsync(TempApp app)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = 400, Height = 800, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();

        return (window, shell);
    }

    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
