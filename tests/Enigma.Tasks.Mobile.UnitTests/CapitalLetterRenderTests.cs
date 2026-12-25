using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input.TextInput;
using Avalonia.Threading;
using Avalonia.VisualTree;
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
/// The boxes that take a name ask the keyboard to start with a capital, and those that take a connection do
/// not. The headless platform has no keyboard, so the tests read what each box asks for.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CapitalLetterRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ThePopupThatAsksForAName_StartsWithACapital()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            Task<string?> prompt = app.Get<IDialogService>().PromptAsync("Add an item", null, "Add");
            Settle(window);

            TextBox box = shell.GetVisualDescendants().OfType<TextBox>().Single(box => box.IsFocused);
            Assert.Equal("PromptInput", box.Name);
            Assert.True(TextInputOptions.GetAutoCapitalization(box));

            app.Get<DialogService>().CancelCommand.Execute(null);
            Assert.Null(await prompt);
            window.Close();
        });
    }

    [Fact]
    public void TheNameOfAListMadeFromACatalog_StartsWithACapital()
    {
        using TempApp app = new();
        app.AddCatalog(CatalogsPageViewModelTests.Holidays);

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<ListsPageViewModel>().NewListFromCatalogCommand.ExecuteAsync(null);
            await app.Get<ChooseCatalogPageViewModel>().Cards[0].ChooseCommand.ExecuteAsync(null);
            Settle(window);

            PickItemsPage page = Assert.IsType<PickItemsPage>(shell.Stack.NavigationStack[^1]);
            TextBox box = Assert.Single(page.GetVisualDescendants().OfType<TextBox>());
            Assert.True(box.IsEffectivelyVisible);
            Assert.True(TextInputOptions.GetAutoCapitalization(box));

            window.Close();
        });
    }

    [Fact]
    public void TheConnectionStringAndThePassword_DoNot()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            (Window window, ShellView shell) = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.RemoteDatabase);
            Settle(window);

            RemoteDatabasePage page = Assert.IsType<RemoteDatabasePage>(shell.Stack.NavigationStack[^1]);
            TextBox[] boxes =
            [
                .. page.GetVisualDescendants()
                    .OfType<TextBox>()
                    .Where(box => AutomationProperties.GetName(box) is "Connection string" or "Password"),
            ];
            Assert.Equal([false, false], boxes.Select(TextInputOptions.GetAutoCapitalization));

            window.Close();
        });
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
