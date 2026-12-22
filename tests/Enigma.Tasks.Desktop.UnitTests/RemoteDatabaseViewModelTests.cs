using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The remote database card: fill in, test, save, remove.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class RemoteDatabaseViewModelTests
{
    private const string NeonUri =
        "postgresql://alex:p%40ss%3Bword@ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech/neondb" +
        "?sslmode=require&channel_binding=require";

    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public RemoteDatabaseViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void FillingIn_SpreadsNeonsUriOverTheFieldsAndForgetsIt()
    {
        Run(context =>
        {
            RemoteDatabaseViewModel form = context.Form;
            form.ConnectionText = NeonUri;

            form.FillCommand.Execute(null);

            Assert.Equal("ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech", form.Host);
            Assert.Equal("5432", form.Port);
            Assert.Equal("neondb", form.Database);
            Assert.Equal("alex", form.Username);
            Assert.Equal("p@ss;word", form.Password);
            Assert.Contains("Require", form.Parameters, StringComparison.Ordinal);
            Assert.Empty(form.ConnectionText);
            Assert.Empty(context.InfoBar.Shown);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void FillingIn_ReportsWhatItLeftOutAndWhatItCannotRead()
    {
        Run(context =>
        {
            context.Form.ConnectionText = "postgres://u@h/d?foo=bar&baz=1";
            context.Form.FillCommand.Execute(null);
            AssertReported(context, InfoBarSeverity.Warning, "Not carried over: foo, baz.");

            context.Form.ConnectionText = "hello";
            context.Form.FillCommand.Execute(null);
            AssertReported(context, InfoBarSeverity.Error, "This is not a connection string this application understands.");
            Assert.Equal("hello", context.Form.ConnectionText);
            Assert.Equal("h", context.Form.Host);

            return Task.CompletedTask;
        });
    }

    [Theory]
    [InlineData("postgres://u@h/d?sslmode=require", null)]
    [InlineData("postgres://u@h/d?sslmode=disable", Strings.RemoteServerNotChecked)]
    [InlineData("postgres://u@h/d?sslmode=disable&foo=bar", Strings.RemoteServerNotChecked + " Not carried over: foo.")]
    [InlineData("Host=h;Database=d;Username=u;SSL Password=KEYPASS", "Not carried over: SSL Password.")]
    public void FillingIn_WarnsAboutAnUncheckedServerAndWhatItLeftOut(string text, string? warning)
    {
        Run(context =>
        {
            context.Form.ConnectionText = text;

            context.Form.FillCommand.Execute(null);

            Assert.Equal(warning, context.InfoBar.Last?.Message);
            Assert.Equal(warning is null ? 0 : 1, context.InfoBar.Shown.Count);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void Saving_KeepsTheConnectionAndItsPasswordAndEmptiesTheBox()
    {
        Run(async context =>
        {
            Assert.Equal("Not set up.", context.Form.StatusText);
            Assert.False(context.Form.RemoveCommand.CanExecute(null));

            await SaveAsync(context);

            Assert.Equal("h", context.App.Settings.Current.RemoteDatabase?.Host);
            Assert.Contains(
                "\"secret\"",
                context.App.Secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
                StringComparison.Ordinal);
            Assert.Equal("h", context.Form.Host);
            Assert.Empty(context.Form.Password);
            Assert.Equal(Strings.RemotePasswordKeep, context.Form.PasswordPlaceholder);
            Assert.True(context.Form.RemoveCommand.CanExecute(null));
            AssertReported(
                context,
                InfoBarSeverity.Success,
                "u@h/d. The password is kept in this system's protected storage.");
        });
    }

    [Fact]
    public void Saving_WhereNothingKeepsAPassword_Warns()
    {
        Run(async context =>
        {
            context.App.Secrets.IsPersistent = false;

            await SaveAsync(context);

            AssertReported(
                context,
                InfoBarSeverity.Warning,
                "This system has nowhere safe to keep the password. It will be asked again after a restart.");
            Assert.EndsWith(Strings.RemotePasswordNotKept, context.Form.StatusText, StringComparison.Ordinal);
            Assert.Empty(context.Form.PasswordPlaceholder);
        });
    }

    [Fact]
    public void SavingWithAnEmptyPassword_KeepsItForTheSameServerOnly()
    {
        Run(async context =>
        {
            await SaveAsync(context);

            context.Form.Database = "other";
            await context.Form.SaveCommand.ExecuteAsync(null);
            Assert.Equal("other", context.App.Settings.Current.RemoteDatabase?.Database);
            Assert.Contains(
                "\"secret\"",
                context.App.Secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
                StringComparison.Ordinal);

            context.Form.Host = "elsewhere";
            await context.Form.SaveCommand.ExecuteAsync(null);
            AssertReported(context, InfoBarSeverity.Error, "Enter the password for this server.");
            Assert.Equal("h", context.App.Settings.Current.RemoteDatabase?.Host);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-1")]
    public void Saving_RefusesAPortThatIsNotOne(string port)
    {
        Run(async context =>
        {
            Fill(context.Form);
            context.Form.Port = port;

            await context.Form.SaveCommand.ExecuteAsync(null);

            AssertReported(context, InfoBarSeverity.Error, "The port must be a number between 1 and 65535.");
            Assert.Equal("secret", context.Form.Password);
        });
    }

    [Fact]
    public void Testing_ReportsTheAnswerAndSavesNothing()
    {
        Run(async context =>
        {
            Fill(context.Form);
            context.App.Tester.Result = new RemoteConnectionResult(RemoteConnectionFailure.None, "Connected to PostgreSQL 17.2.");
            await context.Form.TestCommand.ExecuteAsync(null);
            AssertReported(context, InfoBarSeverity.Success, "Connected to PostgreSQL 17.2.");

            context.App.Tester.Result = new RemoteConnectionResult(RemoteConnectionFailure.TimedOut, "Too slow.");
            await context.Form.TestCommand.ExecuteAsync(null);
            AssertReported(context, InfoBarSeverity.Error, "Too slow.");

            Assert.False(context.Form.IsConfigured);
            Assert.False(context.Form.IsBusy);
        });
    }

    [Fact]
    public void Removing_AsksFirst()
    {
        Run(async context =>
        {
            await SaveAsync(context);

            await context.Form.RemoveCommand.ExecuteAsync(null);
            Assert.Equal(Strings.RemoteRemoveTitle, context.Dialogs.Last?.Title);
            Assert.True(context.Form.IsConfigured);
            Assert.Equal("h", context.Form.Host);

            context.Dialogs.Respond = _ => DialogResult.Primary;
            await context.Form.RemoveCommand.ExecuteAsync(null);
            Assert.Null(context.App.Settings.Current.RemoteDatabase);
            Assert.Empty(context.App.Secrets.Secrets);
            Assert.Empty(context.Form.Host);
            Assert.Empty(context.Form.Username);
            Assert.Equal("Not set up.", context.Form.StatusText);
            Assert.False(context.Form.RemoveCommand.CanExecute(null));
        });
    }

    [Fact]
    public void ARemovalThatCannotDeleteThePassword_KeepsTheFormAndCanBeTriedAgain()
    {
        Run(async context =>
        {
            await SaveAsync(context);
            context.Dialogs.Respond = _ => DialogResult.Primary;
            context.App.Secrets.Failure = new SecretStoreException("The keyring did not answer.");

            await context.Form.RemoveCommand.ExecuteAsync(null);

            AssertReported(
                context,
                InfoBarSeverity.Error,
                "Nothing was removed: the password is still stored. The keyring did not answer.");
            Assert.Equal(("h", "d", "u"), (context.Form.Host, context.Form.Database, context.Form.Username));
            Assert.True(context.Form.IsConfigured);
            Assert.True(context.Form.RemoveCommand.CanExecute(null));

            context.App.Secrets.Failure = null;
            await context.Form.RemoveCommand.ExecuteAsync(null);

            Assert.False(context.Form.IsConfigured);
            Assert.Empty(context.Form.Host);
            Assert.Empty(context.App.Secrets.Secrets);
        });
    }

    [Fact]
    public void ASavedConnection_IsShownWithoutItsPassword()
    {
        Run(async context =>
        {
            await context.App.Settings.UpdateAsync(settings => settings with
            {
                RemoteDatabase = new RemoteDatabaseSettings
                {
                    Host = "h",
                    Port = 6543,
                    Database = "d",
                    Username = "u",
                    Parameters = "Timeout=5",
                    PasswordSaved = true,
                },
            });

            RemoteDatabaseViewModel form = context.App.BuildRemoteForm(context.InfoBar, context.Dialogs);

            Assert.Equal(
                ("h", "6543", "d", "u", "Timeout=5", ""),
                (form.Host, form.Port, form.Database, form.Username, form.Parameters, form.Password));
        });
    }

    [Fact]
    public void TheCard_ShowsTheForm()
    {
        Run(async context =>
        {
            // The narrowest window the shell allows.
            Window window = new()
            {
                Width = 640,
                Height = 900,
                Content = new SettingsPageView
                {
                    DataContext = new SettingsPageViewModel(
                        context.App.Settings,
                        context.App.Location,
                        new RecordingSystemInterop(),
                        context.Form),
                },
            };

            window.Show();

            try
            {
                SettingsCardExpander card = window.GetVisualDescendants()
                    .OfType<SettingsCardExpander>()
                    .Single(expander => expander.Header == Strings.RemoteHeader);
                Assert.False(card.IsExpanded);

                card.IsExpanded = true;
                window.UpdateLayout();

                TextBox[] boxes = [.. card.GetVisualDescendants().OfType<TextBox>()];
                Assert.Equal(7, boxes.Length);

                // Pasting into the masked box works, copying out of it does not.
                await window.Clipboard!.SetTextAsync(NeonUri);
                boxes[0].Focus();
                boxes[0].Paste();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(NeonUri, context.Form.ConnectionText);
                boxes[0].SelectAll();
                Assert.False(boxes[0].CanCopy);
                card.GetVisualDescendants()
                    .OfType<Button>()
                    .Single(button => button.Command == context.Form.FillCommand)
                    .Command!.Execute(null);
                Assert.Equal("neondb", boxes[3].Text);
                Assert.Equal("p@ss;word", boxes[5].Text);
                Assert.True(string.IsNullOrEmpty(boxes[0].Text));

                // The pasted string and the password are masked, and nothing else.
                Assert.Equal([0, 5], Enumerable.Range(0, boxes.Length).Where(index => boxes[index].PasswordChar != default));
                Assert.All(boxes, box => Assert.True(box.Bounds.Width > 60));
                Assert.Equal(4, card.GetVisualDescendants().OfType<Button>().Count(button => button.Command is not null));
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void AssertReported(FormContext context, InfoBarSeverity severity, string message)
    {
        Assert.Equal(message, context.InfoBar.Last?.Message);
        Assert.Equal(severity, context.InfoBar.Last?.Severity);
    }

    private static void Fill(RemoteDatabaseViewModel form)
    {
        form.Host = " h ";
        form.Database = "d";
        form.Username = "u";
        form.Password = "secret";
    }

    private static async Task SaveAsync(FormContext context)
    {
        Fill(context.Form);
        await context.Form.SaveCommand.ExecuteAsync(null);
    }

    private void Run(Func<FormContext, Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using FormContext context = new();
            await body(context);
        });

    private sealed class FormContext : IDisposable
    {
        public FormContext() => Form = App.BuildRemoteForm(InfoBar, Dialogs);

        public TempApp App { get; } = new();

        public RecordingInfoBarService InfoBar { get; } = new();

        public ScriptedContentDialogService Dialogs { get; } = new();

        public RemoteDatabaseViewModel Form { get; }

        public void Dispose() => App.Dispose();
    }
}
