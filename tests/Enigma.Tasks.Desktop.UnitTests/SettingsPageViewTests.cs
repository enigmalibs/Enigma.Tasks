using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// What the Settings page's Database card does on screen, where a box and its binding have a say.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SettingsPageViewTests
{
    private const string Template = "Host=h;Port=5432;Database=d;Username=u;Password=%password%";

    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public SettingsPageViewTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void TheForm_HasThreeNamedBoxes_AndMasksThePasswordOnly()
    {
        Run((_, card, _) =>
        {
            TextBox[] boxes = [.. card.GetVisualDescendants().OfType<TextBox>()];

            Assert.Equal(["Your name", "Connection string", "Password"], boxes.Select(AutomationProperties.GetName));
            Assert.Equal([false, false, true], boxes.Select(box => box.PasswordChar != default));
            Assert.All(boxes, box => Assert.True(box.Bounds.Width > 60));
            Assert.Equal(
                ["Test connection", "Save", "Remove", "Export everything…", "Import a backup…"],
                card.GetVisualDescendants().OfType<Button>().Where(button => button.Command is not null).Select(AutomationProperties.GetName));

            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// An import adds the lists one by one to the database in use: changing it half-way would split them.
    /// </summary>
    [Fact]
    public void WhileABackupRuns_TheDatabaseCannotBeChanged_AndTheOtherWayRound()
    {
        Run(async (app, picker, card, form) =>
        {
            BackupViewModel backup = ((SettingsPageViewModel)card.DataContext!).Backup;
            ToggleSwitch toggle = Assert.Single(card.GetVisualDescendants().OfType<ToggleSwitch>());
            Button save = Named("Save");
            Button import = Named("Import a backup…");
            TaskCompletionSource answer = new();
            picker.BackupDestination = Path.Combine(app.Root, "backup.json");
            app.RemoteRepository.ReadGate = answer.Task;

            Task running = backup.ExportCommand.ExecuteAsync(null);
            Assert.Equal((false, false), (toggle.IsEffectivelyEnabled, save.IsEffectivelyEnabled));
            answer.SetResult();
            await running;
            Assert.Equal((true, true), (toggle.IsEffectivelyEnabled, save.IsEffectivelyEnabled));

            answer = new TaskCompletionSource();
            app.RemoteRepository.ReadGate = answer.Task;
            form.UseRemote = false;
            await form.LastSwitch;
            form.UseRemote = true;
            Assert.False(import.IsEffectivelyEnabled);
            answer.SetResult();
            await form.LastSwitch;
            Assert.True(import.IsEffectivelyEnabled);

            Button Named(string name)
                => card.GetVisualDescendants().OfType<Button>().Single(button => AutomationProperties.GetName(button) == name);
        });
    }

    [Fact]
    public void TheSwitch_ShowsTheFileOrTheForm()
    {
        Run(async (window, card, form) =>
        {
            ToggleSwitch toggle = Assert.Single(card.GetVisualDescendants().OfType<ToggleSwitch>());
            Assert.Equal(Strings.DatabaseToggle, AutomationProperties.GetName(toggle));
            Assert.True(toggle.IsChecked);
            Assert.True(toggle.IsEffectivelyEnabled);
            Assert.True(Box(card, Strings.RemoteConnection).IsEffectivelyVisible);
            Assert.False(LocalHint().IsEffectivelyVisible);

            toggle.IsChecked = false;
            await form.LastSwitch;
            window.UpdateLayout();

            Assert.False(form.UseRemote);
            Assert.False(Box(card, Strings.RemoteConnection).IsEffectivelyVisible);
            Assert.True(LocalHint().IsEffectivelyVisible);

            TextBlock LocalHint()
                => card.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.DatabaseLocalHint);
        });
    }

    /// <summary>
    /// The view model rewrites the text while the box is still handing it over: the box has to show it.
    /// </summary>
    [Fact]
    public void AnAddressPastedIntoTheBox_IsReplacedOnScreen()
    {
        Run(async (window, card, form) =>
        {
            TextBox connection = Box(card, Strings.RemoteConnection);
            await window.Clipboard!.SetTextAsync("postgresql://u:hunter2@h/d");
            connection.Focus();
            connection.Paste();
            await SettleAsync();

            Assert.Equal((Template, "hunter2"), (form.ConnectionText, form.Password));
            Assert.Equal(Template, connection.Text);
            Assert.Equal("hunter2", Box(card, Strings.RemotePassword).Text);

            // Undoing the paste must not bring the password back either.
            connection.Undo();
            await SettleAsync();
            Assert.DoesNotContain("hunter2", connection.Text ?? "", StringComparison.Ordinal);
            Assert.Equal(form.ConnectionText, connection.Text ?? "");
        });
    }

    [Fact]
    public void AnAddressSetAsText_IsReplacedOnScreen()
    {
        Run(async (_, card, _) =>
        {
            TextBox connection = Box(card, Strings.RemoteConnection);

            connection.Text = "postgresql://u:hunter2@h/d";
            await SettleAsync();

            Assert.Equal(Template, connection.Text);
        });
    }

    private static TextBox Box(SettingsCardExpander card, string name)
        => card.GetVisualDescendants().OfType<TextBox>().Single(box => AutomationProperties.GetName(box) == name);

    private static async Task SettleAsync()
    {
        Dispatcher.UIThread.RunJobs();
        await Task.Delay(1);
        Dispatcher.UIThread.RunJobs();
    }

    private void Run(Func<Window, SettingsCardExpander, DatabaseViewModel, Task> body)
        => Run((_, _, card, form) => body((Window)TopLevel.GetTopLevel(card)!, card, form));

    private void Run(Func<TempApp, ScriptedFilePicker, SettingsCardExpander, DatabaseViewModel, Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using TempApp app = new();
            ScriptedFilePicker picker = new();
            DatabaseViewModel form = app.BuildDatabaseCard(new RecordingInfoBarService(), new ScriptedContentDialogService());

            // The narrowest window the shell allows.
            Window window = new()
            {
                Width = 640,
                Height = 900,
                Content = new SettingsPageView
                {
                    DataContext = new SettingsPageViewModel(
                        app.Settings,
                        app.Location,
                        form,
                        app.BuildBackup(picker, new RecordingInfoBarService())),
                },
            };

            window.Show();

            try
            {
                SettingsCardExpander card = window.GetVisualDescendants()
                    .OfType<SettingsCardExpander>()
                    .Single(expander => expander.Header == Strings.DatabaseHeader);
                Assert.True(card.IsExpanded);
                form.UseRemote = true;
                await form.LastSwitch;
                window.UpdateLayout();

                await body(app, picker, card, form);
            }
            finally
            {
                window.Close();
            }
        });
}
