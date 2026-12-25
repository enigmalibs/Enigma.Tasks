using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// What is typed stays above the on-screen keyboard, on a phone held upright and sideways. The headless
/// platform has no keyboard, so the tests say where it is.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class KeyboardRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(400, 800, 480)]
    [InlineData(320, 568, 300)]
    [InlineData(915, 411, 190)]
    public void APromptsBox_IsWhollyAboveTheKeyboard(double width, double height, double keyboardTop)
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app, width, height);
            Task<string?> prompt = app.Get<IDialogService>().PromptAsync("New list", null, "Create");
            Settle(window);
            TextBox box = Box(shell, "PromptInput");
            Assert.True(box.IsFocused);
            Rect before = BoundsIn(window, box);

            Open(window, shell, keyboardTop);
            AssertIsVisible(window, box, 24, keyboardTop);

            Close(window, shell);
            Assert.Equal(before, BoundsIn(window, box));

            app.Get<DialogService>().CancelCommand.Execute(null);
            Assert.Null(await prompt);
            window.Close();
        });
    }

    [Theory]
    [InlineData(400, 800, 480)]
    [InlineData(320, 568, 300)]
    [InlineData(915, 411, 190)]
    public void EachBoxOfAForm_IsWhollyAboveTheKeyboard(double width, double height, double keyboardTop)
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app, width, height);
            await app.Get<INavigationService>().PushAsync(ShellPage.RemoteDatabase);
            window.UpdateLayout();
            RemoteDatabasePage page = Assert.IsType<RemoteDatabasePage>(shell.Stack.NavigationStack[^1]);
            double pageTop = BoundsIn(window, page).Top;
            Rect before = BoundsIn(window, page);
            TextBox[] boxes = [.. page.GetVisualDescendants().OfType<TextBox>()];
            Assert.Equal(3, boxes.Length);

            // The last one has the focus as the keyboard opens; the others get it with the keyboard open.
            boxes[2].Focus();
            Open(window, shell, keyboardTop);
            AssertIsVisible(window, boxes[2], pageTop, keyboardTop);
            boxes[0].Focus();
            Settle(window);
            AssertIsVisible(window, boxes[0], pageTop, keyboardTop);
            boxes[1].Focus();
            Settle(window);
            AssertIsVisible(window, boxes[1], pageTop, keyboardTop);

            Close(window, shell);
            Assert.Equal(before, BoundsIn(window, page));

            window.Close();
        });
    }

    /// <summary>
    /// Above the keyboard, the tabs would take a third of the height a phone held sideways has left.
    /// </summary>
    [Fact]
    public void TheTabs_StayBehindTheKeyboard()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app, 400, 800);
            Rect[] before = [.. shell.GetVisualDescendants().OfType<TabItem>().Select(tab => BoundsIn(window, tab))];

            Open(window, shell, 480);

            Assert.Equal(before, shell.GetVisualDescendants().OfType<TabItem>().Select(tab => BoundsIn(window, tab)));
            Assert.Equal(480, BoundsIn(window, shell.Stack).Bottom);

            window.Close();
        });
    }

    private static async Task<(Window Window, ShellView Shell)> ShowAsync(TempApp app, double width, double height)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = width, Height = height, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();
        Close(window, shell);

        return (window, shell);
    }

    private static void Open(Window window, ShellView shell, double keyboardTop)
        => Apply(window, shell, new Rect(0, keyboardTop, window.Width, window.Height - 20 - keyboardTop));

    private static void Close(Window window, ShellView shell)
        => Apply(window, shell, new Rect(0, window.Height - 20, window.Width, 0));

    private static void Apply(Window window, ShellView shell, Rect keyboard)
    {
        Thickness safeArea = new(0, 24, 0, 20);
        shell.Tabs.SafeAreaPadding = safeArea;
        shell.ApplyInsets(KeyboardInsets.From(safeArea, window.Height, keyboard));
        Settle(window);
    }

    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static TextBox Box(ShellView shell, string name)
        => shell.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == name);

    private static void AssertIsVisible(Window window, TextBox box, double top, double bottom)
    {
        Rect bounds = BoundsIn(window, box);
        Rect room = bounds;

        foreach (Visual clip in box.GetVisualAncestors().Where(ancestor => ancestor.ClipToBounds))
        {
            room = room.Intersect(BoundsIn(window, clip));
        }

        Assert.True(bounds.Top >= top && bounds.Bottom <= bottom, $"The box at {bounds} is not between {top} and {bottom}.");
        Assert.True(room == bounds, $"Only {room} of the box at {bounds} is visible.");
        Assert.True(box.IsFocused);
    }

    private static Rect BoundsIn(Window window, Visual visual)
        => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);
}
