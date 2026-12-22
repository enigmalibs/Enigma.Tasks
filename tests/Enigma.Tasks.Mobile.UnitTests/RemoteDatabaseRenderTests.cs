using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Remote database page as a phone shows it, reached from the Settings page in the real shell.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class RemoteDatabaseRenderTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ThePage_ShowsItsBoxesAndButtonsAtAThumbsHeight()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            ShellView shell = App.CreateShell(app.Services);
            Window window = new() { Width = 400, Height = 1100, Content = shell };
            window.Show();
            await app.Get<ShellViewModel>().InitializeAsync();

            await app.Get<ListsPageViewModel>().SettingsCommand.ExecuteAsync(null);
            window.UpdateLayout();
            SettingsPage settings = Assert.IsType<SettingsPage>(Top(shell));
            Button open = settings.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Set up"));
            Assert.Same(app.Get<SettingsPageViewModel>().RemoteDatabaseCommand, open.Command);

            await app.Get<SettingsPageViewModel>().RemoteDatabaseCommand.ExecuteAsync(null);
            app.Get<RemoteDatabasePageViewModel>().Host = "db.example.org";
            window.UpdateLayout();
            RemoteDatabasePage page = Assert.IsType<RemoteDatabasePage>(Top(shell));

            TextBox[] boxes = [.. page.GetVisualDescendants().OfType<TextBox>()];
            Assert.Equal(
                ["Connection string", "Host", "Port", "Database", "User name", "Password", "Additional parameters"],
                boxes.Select(AutomationProperties.GetName));
            Assert.Equal("db.example.org", boxes[1].Text);
            Assert.Equal("5432", boxes[2].Text);

            // The pasted string and the password are masked, and nothing else.
            Assert.Equal([0, 5], Enumerable.Range(0, boxes.Length).Where(index => boxes[index].PasswordChar != default));
            Assert.All(boxes, box => Assert.True(box.Bounds.Height >= 48));

            Button[] buttons = [.. page.GetVisualDescendants().OfType<Button>().Where(button => button.Command is not null)];
            Assert.Equal(["Fill in", "Test connection", "Save", "Remove"], buttons.Select(AutomationProperties.GetName));
            Assert.All(buttons, button => Assert.True(button.Bounds.Height >= 48));
            Assert.False(buttons[3].IsEffectivelyEnabled);

            // Pasting into the masked box works, copying out of it does not.
            await window.Clipboard!.SetTextAsync("postgres://u:hunter2@h:6543/d");
            boxes[0].Focus();
            boxes[0].Paste();
            Dispatcher.UIThread.RunJobs();
            boxes[0].SelectAll();
            Assert.False(boxes[0].CanCopy);
            buttons[0].Command!.Execute(null);
            Assert.Equal(["", "h", "6543", "d", "u", "hunter2", ""], boxes.Select(box => box.Text ?? ""));

            window.Close();
        });
    }

    [Fact]
    public void LeavingThePage_ForgetsTheTypedSecretsOnly()
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            ShellView shell = App.CreateShell(app.Services);
            Window window = new() { Width = 400, Height = 1100, Content = shell };
            window.Show();
            await app.Get<ShellViewModel>().InitializeAsync();
            INavigationService navigation = app.Get<INavigationService>();
            RemoteDatabasePageViewModel form = app.Get<RemoteDatabasePageViewModel>();

            await navigation.PushAsync(ShellPage.RemoteDatabase);
            window.UpdateLayout();
            (form.ConnectionText, form.Password) = ("postgres://u:hunter2@h/d", "hunter2");
            (form.Host, form.Username, form.Parameters) = ("h", "u", "Timeout=5");
            window.UpdateLayout();
            Assert.Equal("hunter2", form.Password);

            await navigation.GoBackAsync();
            window.UpdateLayout();
            Assert.Equal(("", ""), (form.ConnectionText, form.Password));

            await navigation.PushAsync(ShellPage.RemoteDatabase);
            window.UpdateLayout();
            RemoteDatabasePage page = Assert.IsType<RemoteDatabasePage>(Top(shell));
            Assert.Equal(
                ["", "h", "5432", "", "u", "", "Timeout=5"],
                page.GetVisualDescendants().OfType<TextBox>().Select(box => box.Text ?? ""));

            window.Close();
        });
    }

    private static object Top(ShellView shell) => ((ShellNavigationPage)shell.NavigationHost.Page!).NavigationStack[^1];
}
