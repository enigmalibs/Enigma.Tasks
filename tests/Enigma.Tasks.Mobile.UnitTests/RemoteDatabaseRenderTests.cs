using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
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
    [Theory]
    [InlineData(ThemePreference.Light, "#1E1F22")]
    [InlineData(ThemePreference.Dark, "#BCBEC4")]
    public void ThePage_ShowsItsBoxesAndButtonsAtAThumbsHeight(ThemePreference theme, string foreground)
    {
        using TempApp app = new();

        fixture.RunAsync(async () =>
        {
            App.ApplyTheme(theme);
            ShellView shell = App.CreateShell(app.Services);
            Window window = new() { Width = 400, Height = 1100, Content = shell };
            window.Show();
            await app.Get<ShellViewModel>().InitializeAsync();

            await app.Get<INavigationService>().PushAsync(ShellPage.Settings);
            window.UpdateLayout();
            SettingsPage settings = Assert.IsType<SettingsPage>(Top(shell));
            Button open = settings.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Set up"));
            Assert.Same(app.Get<SettingsPageViewModel>().Database.RemoteDatabaseCommand, open.Command);
            ToggleSwitch toggle = Assert.Single(settings.GetVisualDescendants().OfType<ToggleSwitch>());
            TextBlock hint = settings.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.DatabaseLocalHint);
            Assert.Equal("Use a remote database", AutomationProperties.GetName(toggle));
            Assert.Contains(toggle.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text == "Use a remote database");
            Assert.True(toggle.Bounds.Height >= 48);
            Assert.Equal((false, true, false), (toggle.IsChecked, hint.IsEffectivelyVisible, open.IsEffectivelyVisible));

            toggle.IsChecked = true;
            await app.Get<SettingsPageViewModel>().Database.LastSwitch;
            window.UpdateLayout();
            Assert.Equal((true, false, true), (app.Get<SettingsPageViewModel>().Database.UseRemote, hint.IsEffectivelyVisible, open.IsEffectivelyVisible));
            Assert.True(toggle.IsEffectivelyEnabled);

            await app.Get<SettingsPageViewModel>().Database.RemoteDatabaseCommand.ExecuteAsync(null);
            window.UpdateLayout();
            RemoteDatabasePage page = Assert.IsType<RemoteDatabasePage>(Top(shell));

            Assert.Equal(Color.Parse(foreground), Assert.IsAssignableFrom<ISolidColorBrush>(page.Foreground).Color);

            TextBox[] boxes = [.. page.GetVisualDescendants().OfType<TextBox>()];
            Assert.Equal(["Your name", "Connection string", "Password"], boxes.Select(AutomationProperties.GetName));
            Assert.Equal([false, false, true], boxes.Select(box => box.PasswordChar != default));
            Assert.All(boxes, box => Assert.True(box.Bounds.Height >= 48), throwIfEmpty: true);

            Button[] buttons = [.. page.GetVisualDescendants().OfType<Button>().Where(button => button.Command is not null)];
            Assert.Equal(["Test connection", "Save", "Remove"], buttons.Select(AutomationProperties.GetName));
            Assert.All(buttons, button => Assert.True(button.Bounds.Height >= 48), throwIfEmpty: true);
            Assert.False(buttons[2].IsEffectivelyEnabled);

            // The box shows what the paste became, long enough to need several lines on a phone.
            await window.Clipboard!.SetTextAsync("postgres://u:hunter2@a-long-host-name.example.org:6543/d");
            boxes[1].Focus();
            boxes[1].Paste();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Equal(
                ["", "Host=a-long-host-name.example.org;Port=6543;Database=d;Username=u;Password=%password%", "hunter2"],
                boxes.Select(box => box.Text ?? ""));
            TextPresenter shown = Assert.Single(boxes[1].GetVisualDescendants().OfType<TextPresenter>());
            Assert.True(shown.TextLayout.TextLines.Count > 1);
            Assert.True(shown.Bounds.Height >= shown.TextLayout.Height);
            Assert.True(boxes[1].Bounds.Right <= 400);

            window.Close();
            App.ApplyTheme(ThemePreference.System);
        });
    }

    [Fact]
    public void LeavingThePage_ForgetsWhatWasTyped()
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
            (form.ProfileName, form.ConnectionText) = ("Jo", "postgres://u:hunter2@h/d");
            window.UpdateLayout();
            Assert.Equal("hunter2", form.Password);

            await navigation.GoBackAsync(ShellTab.Settings);
            window.UpdateLayout();
            Assert.Equal(("", "", ""), (form.ProfileName, form.ConnectionText, form.Password));

            await navigation.PushAsync(ShellPage.RemoteDatabase);
            window.UpdateLayout();
            RemoteDatabasePage page = Assert.IsType<RemoteDatabasePage>(Top(shell));
            Assert.All(page.GetVisualDescendants().OfType<TextBox>(), box => Assert.Equal("", box.Text ?? ""), throwIfEmpty: true);

            window.Close();
        });
    }

    private static object Top(ShellView shell) => shell.Stack.NavigationStack[^1];
}
