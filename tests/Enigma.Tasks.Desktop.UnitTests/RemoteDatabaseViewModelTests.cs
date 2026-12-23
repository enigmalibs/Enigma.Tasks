using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The remote database card: paste or type a connection, test, save, remove.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class RemoteDatabaseViewModelTests
{
    private const string NeonUri =
        "postgresql://alex:p%40ss%3Bword@ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech/neondb" +
        "?sslmode=require&channel_binding=require";

    private const string Saved = "Host=h;Port=5432;Database=d;Username=u;Password=%password%";

    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public RemoteDatabaseViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void PastingAnAddress_LeavesTheTemplateAndMovesThePassword()
    {
        Run(context =>
        {
            RemoteDatabaseViewModel form = context.Form;

            form.ConnectionText = NeonUri;

            Assert.Equal(
                "Host=ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech;Port=5432;Database=neondb;Username=alex;" +
                "Password=%password%;Channel Binding=Require",
                form.ConnectionText);
            Assert.Equal("p@ss;word", form.Password);
            Assert.Empty(context.InfoBar.Shown);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void PastingARealPasswordOverItsPlaceholder_MovesItToo()
    {
        Run(context =>
        {
            context.Form.ConnectionText = Saved;
            Assert.Equal((Saved, ""), (context.Form.ConnectionText, context.Form.Password));

            context.Form.ConnectionText = Saved.Replace("%password%", "hunter2", StringComparison.Ordinal);

            Assert.Equal((Saved, "hunter2"), (context.Form.ConnectionText, context.Form.Password));

            return Task.CompletedTask;
        });
    }

    [Theory]
    [InlineData("postgres://u@h/d?sslmode=require", null)]
    [InlineData("postgres://u@h/d?sslmode=disable", Strings.RemoteServerNotChecked)]
    [InlineData("postgres://u@h/d?sslmode=disable&foo=bar", Strings.RemoteServerNotChecked + " Not carried over: foo.")]
    [InlineData("postgres://u@h/d?foo=bar&baz=1", "Not carried over: foo, baz.")]
    [InlineData("Host=h;Database=d;Username=u;SSL Password=KEYPASS", "Not carried over: SSL Password.")]
    public void Pasting_WarnsAboutAnUncheckedServerAndWhatItLeftOut(string text, string? warning)
    {
        Run(context =>
        {
            context.Form.ConnectionText = text;

            Assert.Equal(warning, context.InfoBar.Last?.Message);
            Assert.Equal(warning is null ? 0 : 1, context.InfoBar.Shown.Count);
            Assert.StartsWith(Saved, context.Form.ConnectionText, StringComparison.Ordinal);

            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Nothing is rewritten under the hands of somebody typing, and still no password is saved in clear.
    /// </summary>
    [Fact]
    public void AStringTypedWithItsPassword_IsLeftAloneUntilItIsSaved()
    {
        Run(async context =>
        {
            const string Typed = "Host=h;Database=d;Username=u;Password=hunter2";
            context.Form.ProfileName = "Jo";

            for (int length = 1; length <= Typed.Length; length++)
            {
                context.Form.ConnectionText = Typed[..length];
                Assert.Equal(Typed[..length], context.Form.ConnectionText);
            }

            Assert.Empty(context.Form.Password);

            await context.Form.SaveCommand.ExecuteAsync(null);

            Assert.Equal((Saved, ""), (context.Form.ConnectionText, context.Form.Password));
            Assert.Contains(
                "\"hunter2\"",
                context.App.Secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
                StringComparison.Ordinal);
            Assert.DoesNotContain(
                "hunter2",
                await System.IO.File.ReadAllTextAsync(context.App.Location.SettingsPath),
                StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WhatIsNotAConnectionString_IsReportedAndNotSaved()
    {
        Run(async context =>
        {
            Fill(context.Form);
            context.Form.ConnectionText = "hello";

            await context.Form.SaveCommand.ExecuteAsync(null);
            AssertReported(context, InfoBarSeverity.Error, "This is not a connection string this application understands.");
            Assert.Equal(Strings.RemoteFailedTitle, context.InfoBar.Last?.Title);

            await context.Form.TestCommand.ExecuteAsync(null);
            Assert.Equal(Strings.RemoteTestTitle, context.InfoBar.Last?.Title);

            Assert.Equal(("hello", "secret"), (context.Form.ConnectionText, context.Form.Password));
            Assert.Null(context.App.Settings.Current.RemoteDatabase);
        });
    }

    [Theory]
    [InlineData("  ", "Enter your name.")]
    [InlineData("A name that goes on and on, well past the end", "A name can be 40 characters at most.")]
    public void Saving_NeedsAName(string name, string expected)
    {
        Run(async context =>
        {
            Fill(context.Form);
            context.Form.ProfileName = name;

            await context.Form.SaveCommand.ExecuteAsync(null);

            AssertReported(context, InfoBarSeverity.Error, expected);
            Assert.Null(context.App.Settings.Current.RemoteDatabase);
            Assert.Empty(context.App.Secrets.Secrets);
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
            Assert.Equal("Jo", context.App.Settings.Current.RemoteDatabase?.ProfileName);
            Assert.Contains(
                "\"secret\"",
                context.App.Secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
                StringComparison.Ordinal);
            Assert.Equal(("Jo", Saved), (context.Form.ProfileName, context.Form.ConnectionText));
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

            context.Form.ConnectionText = Saved.Replace("Database=d", "Database=other", StringComparison.Ordinal);
            await context.Form.SaveCommand.ExecuteAsync(null);
            Assert.Equal("other", context.App.Settings.Current.RemoteDatabase?.Database);
            Assert.Contains(
                "\"secret\"",
                context.App.Secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
                StringComparison.Ordinal);

            context.Form.ConnectionText = Saved.Replace("Host=h", "Host=elsewhere", StringComparison.Ordinal);
            await context.Form.SaveCommand.ExecuteAsync(null);
            AssertReported(context, InfoBarSeverity.Error, "Enter the password for this server.");
            Assert.Equal("h", context.App.Settings.Current.RemoteDatabase?.Host);
        });
    }

    [Theory]
    [InlineData("Host=h;Port=70000;Database=d;Username=u", "The port must be a number between 1 and 65535.")]
    [InlineData("Host=h;Username=u", "The connection string needs the database's name: Database=…")]
    [InlineData("Host=h;Database=d", "The connection string needs the user name: Username=…")]
    public void Saving_SaysWhatTheConnectionStringLacks(string text, string expected)
    {
        Run(async context =>
        {
            Fill(context.Form);
            context.Form.ConnectionText = text;

            await context.Form.SaveCommand.ExecuteAsync(null);

            AssertReported(context, InfoBarSeverity.Error, expected);
            Assert.Equal("secret", context.Form.Password);
        });
    }

    /// <summary>
    /// For a server without a trusted certificate, it is the only way in: it is kept, and said each time.
    /// </summary>
    [Fact]
    public void Saving_WithoutACheckedServer_SaysSo()
    {
        Run(async context =>
        {
            Fill(context.Form);
            context.Form.ConnectionText = Saved + ";SSL Mode=Require";

            await context.Form.SaveCommand.ExecuteAsync(null);

            Assert.Equal("SSL Mode=Require", context.App.Settings.Current.RemoteDatabase?.Parameters);
            Assert.Equal(Saved + ";SSL Mode=Require", context.Form.ConnectionText);
            AssertReported(
                context,
                InfoBarSeverity.Warning,
                "u@h/d. The password is kept in this system's protected storage. " + Strings.RemoteServerNotChecked);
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
            Assert.Equal(Saved, context.Form.ConnectionText);

            context.Dialogs.Respond = _ => DialogResult.Primary;
            await context.Form.RemoveCommand.ExecuteAsync(null);
            Assert.Null(context.App.Settings.Current.RemoteDatabase);
            Assert.Empty(context.App.Secrets.Secrets);
            Assert.Equal(("", ""), (context.Form.ProfileName, context.Form.ConnectionText));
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
            Assert.Equal(("Jo", Saved), (context.Form.ProfileName, context.Form.ConnectionText));
            Assert.True(context.Form.IsConfigured);
            Assert.True(context.Form.RemoveCommand.CanExecute(null));

            context.App.Secrets.Failure = null;
            await context.Form.RemoveCommand.ExecuteAsync(null);

            Assert.False(context.Form.IsConfigured);
            Assert.Empty(context.Form.ConnectionText);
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
                    ProfileName = "Jo",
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
                ("Jo", "Host=h;Port=6543;Database=d;Username=u;Password=%password%;Timeout=5", ""),
                (form.ProfileName, form.ConnectionText, form.Password));
        });
    }

    [Fact]
    public void ForgettingWhatWasTyped_ShowsTheSavedConnectionAgain()
    {
        Run(async context =>
        {
            await SaveAsync(context);
            context.Form.ProfileName = "Someone else";
            context.Form.ConnectionText = "postgres://u:hunter2@elsewhere/d";
            Assert.Equal("hunter2", context.Form.Password);

            context.Form.ForgetTypedSecrets();

            Assert.Equal(("Jo", Saved, ""), (context.Form.ProfileName, context.Form.ConnectionText, context.Form.Password));
        });
    }

    private static void AssertReported(FormContext context, InfoBarSeverity severity, string message)
    {
        Assert.Equal(message, context.InfoBar.Last?.Message);
        Assert.Equal(severity, context.InfoBar.Last?.Severity);
    }

    private static void Fill(RemoteDatabaseViewModel form)
    {
        form.ProfileName = " Jo ";
        form.ConnectionText = " Host=h;Database=d;Username=u ";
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
