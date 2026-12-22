using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Remote database page: fill in, test, save, remove.
/// </summary>
public sealed class RemoteDatabasePageViewModelTests : IDisposable
{
    private const string NeonUri =
        "postgresql://alex:p%40ss%3Bword@ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech/neondb" +
        "?sslmode=require&channel_binding=require";

    private readonly RecordingSecretStore _secrets = new();
    private readonly ScriptedConnectionTester _tester = new();
    private readonly RecordingNavigation _navigation = new();
    private readonly RecordingNotifications _notifications = new();
    private readonly ScriptedDialogs _dialogs = new();
    private readonly TempApp _app;

    /// <summary>
    /// Initialises a new instance: the application's own container, with everything outside it faked.
    /// </summary>
    public RemoteDatabasePageViewModelTests()
        => _app = new TempApp(services =>
        {
            services.AddSingleton<ISecretStore>(_secrets);
            services.AddSingleton<IRemoteConnectionTester>(_tester);
            services.AddSingleton<INavigationService>(_navigation);
            services.AddSingleton<INotificationService>(_notifications);
            services.AddSingleton<IDialogService>(_dialogs);
        });

    private RemoteDatabasePageViewModel Page => _app.Get<RemoteDatabasePageViewModel>();

    private RemoteDatabaseSettings? Saved => _app.Get<ISettingsService>().Current.RemoteDatabase;

    /// <inheritdoc />
    public void Dispose() => _app.Dispose();

    [Fact]
    public void FillingIn_SpreadsNeonsUriOverTheFieldsAndForgetsIt()
    {
        Page.ConnectionText = NeonUri;

        Page.FillCommand.Execute(null);

        Assert.Equal("ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech", Page.Host);
        Assert.Equal("5432", Page.Port);
        Assert.Equal("neondb", Page.Database);
        Assert.Equal("alex", Page.Username);
        Assert.Equal("p@ss;word", Page.Password);
        Assert.Contains("Require", Page.Parameters, StringComparison.Ordinal);
        Assert.Empty(Page.ConnectionText);
        Assert.Empty(_notifications.Shown);
    }

    [Fact]
    public void FillingIn_ReportsWhatItLeftOutAndWhatItCannotRead()
    {
        Page.ConnectionText = "postgres://u@h/d?foo=bar&baz=1";
        Page.FillCommand.Execute(null);
        Page.ConnectionText = "hello";
        Page.FillCommand.Execute(null);

        Assert.Equal(
            ["Not carried over: foo, baz.", "This is not a connection string this application understands."],
            _notifications.Shown);
        Assert.Equal("h", Page.Host);
    }

    [Theory]
    [InlineData("postgres://u@h/d?sslmode=require", null)]
    [InlineData("postgres://u@h/d?sslmode=disable", Strings.RemoteServerNotChecked)]
    [InlineData("postgres://u@h/d?sslmode=disable&foo=bar", Strings.RemoteServerNotChecked + " Not carried over: foo.")]
    [InlineData("Host=h;Database=d;Username=u;SSL Password=KEYPASS", "Not carried over: SSL Password.")]
    public void FillingIn_WarnsAboutAnUncheckedServerAndWhatItLeftOut(string text, string? warning)
    {
        Page.ConnectionText = text;

        Page.FillCommand.Execute(null);

        Assert.Equal(warning is null ? [] : [warning], _notifications.Shown);
    }

    [Fact]
    public async Task Saving_KeepsTheConnectionAndGoesBack()
    {
        Assert.Equal("Not set up.", Page.StatusText);
        Assert.False(Page.RemoveCommand.CanExecute(null));

        await SaveAsync();

        Assert.Equal(new RemoteDatabaseSettings { Host = "h", Database = "d", Username = "u", PasswordSaved = true }, Saved);
        Assert.Contains(
            "\"secret\"",
            _secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
            StringComparison.Ordinal);
        Assert.Empty(Page.Password);
        Assert.Equal("u@h/d. The password is kept by the phone's secure storage.", Page.StatusText);
        Assert.Equal(Strings.RemotePasswordKeep, Page.PasswordPlaceholder);
        Assert.Equal(["Connection saved."], _notifications.Shown);
        Assert.Equal(1, _navigation.Backs);
    }

    [Fact]
    public async Task SavingWithAnEmptyPassword_KeepsItForTheSameServerOnly()
    {
        await SaveAsync();

        Page.Database = "other";
        await Page.SaveCommand.ExecuteAsync(null);
        Page.Host = "elsewhere";
        await Page.SaveCommand.ExecuteAsync(null);

        Assert.Equal("other", Saved?.Database);
        Assert.Equal("h", Saved?.Host);
        Assert.Contains(
            "\"secret\"",
            _secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
            StringComparison.Ordinal);
        Assert.Equal("Enter the password for this server.", _notifications.Shown[^1]);
        Assert.Equal(2, _navigation.Backs);
    }

    [Fact]
    public async Task Saving_RefusesAPortThatIsNotOne()
    {
        Fill();
        Page.Port = "abc";

        await Page.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["The port must be a number between 1 and 65535."], _notifications.Shown);
        Assert.Null(Saved);
        Assert.Equal(0, _navigation.Backs);
    }

    /// <summary>
    /// The shared interface on its own, before a platform's head brings a real store.
    /// </summary>
    [Fact]
    public async Task Saving_WithNoPlatformStore_SaysThePasswordWillBeAskedAgain()
    {
        using TempApp app = new(services =>
        {
            RecordingNavigation.Register(services);
            services.AddSingleton<INotificationService>(_notifications);
        });
        RemoteDatabasePageViewModel page = app.Get<RemoteDatabasePageViewModel>();
        (page.Host, page.Database, page.Username, page.Password) = ("h", "d", "u", "secret");

        await page.SaveCommand.ExecuteAsync(null);

        Assert.False(app.Get<ISettingsService>().Current.RemoteDatabase?.PasswordSaved);
        Assert.Equal(
            ["This system has nowhere safe to keep the password. It will be asked again after a restart."],
            _notifications.Shown);
        Assert.EndsWith(Strings.RemotePasswordNotKept, page.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Testing_ReportsTheAnswerAndStaysOnThePage()
    {
        Fill();
        _tester.Result = new RemoteConnectionResult(RemoteConnectionFailure.TimedOut, "Too slow.");

        await Page.TestCommand.ExecuteAsync(null);

        Assert.Equal(["Too slow."], _notifications.Shown);
        Assert.Null(Saved);
        Assert.False(Page.IsBusy);
        Assert.Equal(0, _navigation.Backs);
    }

    [Fact]
    public async Task Removing_AsksFirstThenGoesBack()
    {
        await SaveAsync();

        await Page.RemoveCommand.ExecuteAsync(null);
        Assert.Equal([(Strings.RemoteRemoveTitle, true)], _dialogs.Asked);
        Assert.NotNull(Saved);
        Assert.Equal(1, _navigation.Backs);

        _dialogs.Answer = true;
        await Page.RemoveCommand.ExecuteAsync(null);
        Assert.Null(Saved);
        Assert.Empty(_secrets.Secrets);
        Assert.Empty(Page.Host);
        Assert.Equal("Not set up.", Page.StatusText);
        Assert.False(Page.RemoveCommand.CanExecute(null));
        Assert.Equal(2, _navigation.Backs);
    }

    [Fact]
    public async Task ARemovalThatCannotDeleteThePassword_StaysOnThePageAndCanBeTriedAgain()
    {
        await SaveAsync();
        _dialogs.Answer = true;
        _secrets.Failure = new SecretStoreException("The storage is broken.");

        await Page.RemoveCommand.ExecuteAsync(null);

        Assert.Equal(
            "Nothing was removed: the password is still stored. The storage is broken.",
            _notifications.Shown[^1]);
        Assert.NotNull(Saved);
        Assert.Equal(("h", "d", "u"), (Page.Host, Page.Database, Page.Username));
        Assert.True(Page.RemoveCommand.CanExecute(null));
        Assert.Equal(1, _navigation.Backs);

        _secrets.Failure = null;
        await Page.RemoveCommand.ExecuteAsync(null);

        Assert.Null(Saved);
        Assert.Empty(_secrets.Secrets);
        Assert.Equal(2, _navigation.Backs);
    }

    private void Fill()
    {
        Page.Host = " h ";
        Page.Database = "d";
        Page.Username = "u";
        Page.Password = "secret";
    }

    private Task SaveAsync()
    {
        Fill();

        return Page.SaveCommand.ExecuteAsync(null);
    }

    private sealed class RecordingNotifications : INotificationService
    {
        public List<string> Shown { get; } = [];

        public void Show(string message, string? actionText = null, Action? action = null) => Shown.Add(message);

        public void Dismiss()
        {
        }
    }

    private sealed class ScriptedDialogs : IDialogService
    {
        public bool Answer { get; set; }

        public List<(string Title, bool Destructive)> Asked { get; } = [];

        public bool IsOpen => false;

        public Task<bool> ConfirmAsync(
            string title,
            string message,
            string confirmText,
            bool destructive = false,
            CancellationToken cancellationToken = default)
        {
            Asked.Add((title, destructive));

            return Task.FromResult(Answer);
        }

        public Task<string?> PromptAsync(
            string title,
            string? initialText,
            string confirmText,
            string? placeholder = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException("This page asks for no text.");

        public bool TryCancel() => false;
    }
}
