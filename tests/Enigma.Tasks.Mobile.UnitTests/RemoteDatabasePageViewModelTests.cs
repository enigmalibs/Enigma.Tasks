using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Remote database page: paste or type a connection, test, save, remove.
/// </summary>
public sealed class RemoteDatabasePageViewModelTests : IDisposable
{
    private const string NotChecked = "The server's identity will not be checked: see SSL Mode in the connection string.";
    private const string NeonUri =
        "postgresql://alex:p%40ss%3Bword@ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech/neondb" +
        "?sslmode=require&channel_binding=require";

    private const string Template = "Host=h;Port=5432;Database=d;Username=u;Password=%password%";

    private static readonly RemoteDatabaseSettings _valid = new()
    {
        ProfileName = "Jo",
        Host = "h",
        Database = "d",
        Username = "u",
        PasswordSaved = true,
    };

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
    public void PastingAnAddress_LeavesTheTemplateAndMovesThePassword()
    {
        Page.ConnectionText = NeonUri;

        Assert.Equal(
            "Host=ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech;Port=5432;Database=neondb;Username=alex;" +
            "Password=%password%;Channel Binding=Require",
            Page.ConnectionText);
        Assert.Equal("p@ss;word", Page.Password);
        Assert.Empty(_notifications.Shown);
    }

    [Theory]
    [InlineData("postgres://u@h/d?sslmode=require", null)]
    [InlineData("postgres://u@h/d?sslmode=disable", NotChecked)]
    [InlineData("postgres://u@h/d?sslmode=disable&foo=bar", NotChecked + " Not carried over: foo.")]
    [InlineData("Host=h;Database=d;Username=u;SSL Password=KEYPASS", "Not carried over: SSL Password.")]
    public void Pasting_WarnsAboutAnUncheckedServerAndWhatItLeftOut(string text, string? warning)
    {
        Page.ConnectionText = text;

        Assert.StartsWith(Template, Page.ConnectionText, StringComparison.Ordinal);
        Assert.Equal(warning is null ? [] : [warning], _notifications.Shown);
    }

    [Fact]
    public async Task AStringTypedWithItsPassword_IsLeftAloneUntilItIsSaved()
    {
        const string Typed = "Host=h;Database=d;Username=u;Password=hunter2";
        Page.ProfileName = "Jo";

        for (int length = 1; length <= Typed.Length; length++)
        {
            Page.ConnectionText = Typed[..length];
            Assert.Equal(Typed[..length], Page.ConnectionText);
        }

        Assert.Empty(Page.Password);

        await Page.SaveCommand.ExecuteAsync(null);

        Assert.Equal((Template, ""), (Page.ConnectionText, Page.Password));
        Assert.Equal(_valid, Saved);
        Assert.Contains(
            "\"hunter2\"",
            _secrets.Secrets[RemoteDatabaseService.PasswordSecretName],
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("  ", "Host=h;Database=d;Username=u", "Enter your name.")]
    [InlineData("Jo", "hello", "This is not a connection string this application understands.")]
    [InlineData("Jo", "Host=h;Port=70000;Database=d;Username=u", "The port must be a number between 1 and 65535.")]
    [InlineData("Jo", "Host=h;Username=u", "The connection string needs the database's name: Database=…")]
    public async Task Saving_SaysWhatIsMissing(string name, string text, string expected)
    {
        (Page.ProfileName, Page.ConnectionText, Page.Password) = (name, text, "secret");

        await Page.SaveCommand.ExecuteAsync(null);

        Assert.Equal([expected], _notifications.Shown);
        Assert.Null(Saved);
        Assert.Empty(_secrets.Secrets);
        Assert.Equal((text, "secret"), (Page.ConnectionText, Page.Password));
        Assert.Equal(0, _navigation.Backs);
    }

    [Fact]
    public async Task Saving_WithoutACheckedServer_SaysSo()
    {
        Fill();
        Page.ConnectionText = Template + ";SSL Mode=Require";

        await Page.SaveCommand.ExecuteAsync(null);

        Assert.Equal("SSL Mode=Require", Saved?.Parameters);
        Assert.Equal(["Connection saved. " + Strings.RemoteServerNotChecked], _notifications.Shown);
    }

    [Fact]
    public async Task ForgettingWhatWasTyped_ShowsTheSavedConnectionAgain()
    {
        await SaveAsync();
        (Page.ProfileName, Page.ConnectionText) = ("Someone else", "postgres://u:hunter2@elsewhere/d");
        Assert.Equal("hunter2", Page.Password);

        Page.ForgetTypedSecrets();

        Assert.Equal(("Jo", Template, ""), (Page.ProfileName, Page.ConnectionText, Page.Password));
    }

    [Fact]
    public async Task Saving_KeepsTheConnectionAndGoesBack()
    {
        Assert.Equal(Strings.RemoteNotSetUp, Page.StatusText);
        Assert.False(Page.RemoveCommand.CanExecute(null));

        await SaveAsync();

        Assert.Equal(_valid, Saved);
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

        Page.ConnectionText = Template.Replace("Database=d", "Database=other", StringComparison.Ordinal);
        await Page.SaveCommand.ExecuteAsync(null);
        Page.ConnectionText = Template.Replace("Host=h", "Host=elsewhere", StringComparison.Ordinal);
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
        (page.ProfileName, page.ConnectionText, page.Password) = ("Jo", Template, "secret");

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
    public async Task LeavingThePage_StopsATest_AndSaysNothing()
    {
        Fill();
        _tester.Gate = new TaskCompletionSource().Task;

        Task test = Page.TestCommand.ExecuteAsync(null);
        Assert.True(Page.IsBusy);
        Page.OnLeft();
        await test;

        Assert.False(Page.IsBusy);
        Assert.Empty(_notifications.Shown);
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
        Assert.Equal(("", ""), (Page.ProfileName, Page.ConnectionText));
        Assert.Equal(Strings.RemoteNotSetUp, Page.StatusText);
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
        Assert.Equal(("Jo", Template), (Page.ProfileName, Page.ConnectionText));
        Assert.True(Page.RemoveCommand.CanExecute(null));
        Assert.Equal(1, _navigation.Backs);

        _secrets.Failure = null;
        await Page.RemoveCommand.ExecuteAsync(null);

        Assert.Null(Saved);
        Assert.Empty(_secrets.Secrets);
        Assert.Equal(2, _navigation.Backs);
    }

    [Fact]
    public async Task Saving_WhileTheRemoteDatabaseIsInUse_ReadsItsLists()
    {
        await _app.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), TestContext.Current.CancellationToken);
        _app.RemoteRepository.Failure = "The server could not be reached.";
        await _app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, TestContext.Current.CancellationToken);

        await SaveAsync();
        Assert.Equal(["Connection saved. The server could not be reached."], _notifications.Shown);

        _app.RemoteRepository.Failure = null;
        await SaveAsync();
        Assert.Equal("Connection saved.", _notifications.Shown[^1]);
        Assert.Equal("There", Assert.Single(_app.Get<IActiveListService>().Entries).List.Name);
    }

    [Fact]
    public async Task Removing_WhileTheRemoteDatabaseIsInUse_StoresWhatWasTypedAndEmptiesTheLists()
    {
        await _app.Server.InsertAsync("l-there", ListKind.List, new TaskList("There"), TestContext.Current.CancellationToken);
        await _app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, TestContext.Current.CancellationToken);
        await SaveAsync();
        IActiveListService lists = _app.Get<IActiveListService>();
        _app.Get<ListOperations>().AddCategory(lists.Entries[0].List, "Habits");
        lists.Touch(lists.Entries[0]);
        _dialogs.Answer = true;

        // The settings change once the connection is gone, and with it the way to the server.
        _app.Get<ISettingsService>().Changed += (_, _) => _app.RemoteRepository.Failure = "The remote database is not set up.";
        await Page.RemoveCommand.ExecuteAsync(null);

        Assert.Single(Assert.Single(await _app.Server.GetAllAsync(ListKind.List, TestContext.Current.CancellationToken)).List.Categories);
        Assert.Empty(lists.Entries);
        Assert.Equal(["Connection saved."], _notifications.Shown);
    }

    private void Fill()
    {
        Page.ProfileName = " Jo ";
        Page.ConnectionText = " Host=h;Database=d;Username=u ";
        Page.Password = "secret";
    }

    private Task SaveAsync()
    {
        Fill();

        return Page.SaveCommand.ExecuteAsync(null);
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
