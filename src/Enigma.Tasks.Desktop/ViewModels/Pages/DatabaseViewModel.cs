using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The Settings page's Database card: which database the lists are in, and the form for the connection to
/// the remote one.
/// </summary>
/// <remarks>
/// The connection is one string, shown with <c>%password%</c> where the password goes. The password only
/// passes through here: one that is pasted with the string moves to its own, masked box, which is emptied
/// once the connection is saved or the page is left. An empty box means "the password already known".
/// </remarks>
public sealed class DatabaseViewModel : ViewModelBase
{
    private readonly IRemoteDatabaseService _remote;
    private readonly IDatabaseSwitcher _switcher;
    private readonly IInfoBarService _infoBar;
    private readonly IContentDialogService _dialogs;
    private readonly BackgroundTasks _background;
    private readonly ILogger<DatabaseViewModel> _logger;
    private bool _isRewriting;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="remote">The connection.</param>
    /// <param name="switcher">Says which database is in use, and changes it.</param>
    /// <param name="infoBar">Where an outcome is reported.</param>
    /// <param name="dialogs">Asks before the connection is removed.</param>
    /// <param name="background">Watches what is not waited for.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public DatabaseViewModel(
        IRemoteDatabaseService remote,
        IDatabaseSwitcher switcher,
        IInfoBarService infoBar,
        IContentDialogService dialogs,
        BackgroundTasks background,
        ILogger<DatabaseViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(remote);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(infoBar);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(logger);

        _remote = remote;
        _logger = logger;
        _background = background;
        _switcher = switcher;
        _infoBar = infoBar;
        _dialogs = dialogs;

        TestCommand = new AsyncRelayCommand(OnTestAsync, () => IsNotBusy);
        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => IsNotBusy);
        RemoveCommand = new AsyncRelayCommand(OnRemoveAsync, () => IsNotBusy && IsConfigured);

        UseRemote = IsRemoteInUse;
        Show(remote.Current ?? new RemoteDatabaseSettings());
    }

    /// <summary>
    /// Gets or sets a value indicating whether the lists are in the remote database. Setting it takes effect
    /// at once, connection or not: the form that would repair the connection is only shown while it is on.
    /// </summary>
    public bool UseRemote
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && value != IsRemoteInUse)
            {
                LastSwitch = SwitchAsync(value ? DatabaseKind.Remote : DatabaseKind.Local);
                _background.Watch(LastSwitch);
            }
        }
    }

    /// <summary>
    /// Gets the change of database that was started last, which a property setter cannot wait for.
    /// </summary>
    internal Task LastSwitch { get; private set; } = Task.CompletedTask;

    private bool IsRemoteInUse => _switcher.Current == DatabaseKind.Remote;

    /// <summary>
    /// Gets or sets the name the person goes by on the database.
    /// </summary>
    public string ProfileName { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets or sets the connection string. A pasted one that holds a password, or is an address, is
    /// rewritten at once.
    /// </summary>
    public string ConnectionText
    {
        get;
        set
        {
            string before = field;

            if (SetProperty(ref field, value) &&
                !_isRewriting &&
                PostgresConnectionString.TryReadPaste(before, value, out PostgresConnectionImport? import))
            {
                TakeOver(import);

                if (Messages.RemoteImported(import) is { } warning)
                {
                    Report(Strings.DatabaseHeader, warning, InfoBarSeverity.Warning);
                }
            }
        }
    } = string.Empty;

    /// <summary>Gets or sets the password, as typed; empty means the one already known.</summary>
    public string Password { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether a connection is saved.
    /// </summary>
    public bool IsConfigured => _remote.Current is not null;

    /// <summary>
    /// Gets what is saved, in a sentence.
    /// </summary>
    public string StatusText => _remote.Current is { } saved
        ? Messages.RemoteSaved(saved.Username, saved.Host, saved.Database) + " " +
            (saved.PasswordSaved ? Strings.RemotePasswordKept : Strings.RemotePasswordNotKept)
        : Strings.RemoteNotSetUp;

    /// <summary>
    /// Gets what the empty password box says.
    /// </summary>
    public string PasswordPlaceholder
        => _remote.Current is { PasswordSaved: true } ? Strings.RemotePasswordKeep : string.Empty;

    /// <summary>Gets the command that tries the connection out, saving nothing.</summary>
    public AsyncRelayCommand TestCommand { get; }

    /// <summary>Gets the command that saves the connection.</summary>
    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Gets the command that forgets the connection, after asking.</summary>
    public AsyncRelayCommand RemoveCommand { get; }

    /// <summary>
    /// Empties the password box, and shows the saved connection again in the others.
    /// </summary>
    /// <remarks>
    /// Called when the page is left: this form lives as long as the application, and a password that was only
    /// tested, or typed into a string that was never saved, would still be there on the next visit.
    /// </remarks>
    public void ForgetTypedSecrets()
    {
        Password = string.Empty;
        Show(_remote.Current ?? new RemoteDatabaseSettings());
    }

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        TestCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
    }

    private async Task SwitchAsync(DatabaseKind kind)
    {
        IsBusy = true;

        try
        {
            string? problem = await _switcher.UseAsync(kind);

            // Without a connection yet, the status line already says what to do.
            if (problem is not null && (kind == DatabaseKind.Local || IsConfigured))
            {
                Report(Strings.DatabaseHeader, problem, InfoBarSeverity.Error);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnTestAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            if (Read(Strings.RemoteTestTitle) is not { } import)
            {
                return;
            }

            RemoteConnectionResult result = await _remote.TestAsync(import.Settings, Password, cancellationToken);

            Report(
                Strings.RemoteTestTitle,
                result.Message,
                result.Succeeded ? InfoBarSeverity.Success : InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnSaveAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            if (Profiles.Check(ProfileName) is { } unnamed)
            {
                Report(Strings.RemoteFailedTitle, unnamed, InfoBarSeverity.Error);

                return;
            }

            if (Read(Strings.RemoteFailedTitle) is not { } import)
            {
                return;
            }

            // What was typed so far belongs to the database that is about to be replaced.
            if (IsRemoteInUse)
            {
                await _switcher.FlushAsync(cancellationToken);
            }

            RemoteDatabaseSettings typed = import.Settings with { ProfileName = ProfileName.Trim() };
            RemoteSaveResult result = await _remote.SaveAsync(typed, Password, cancellationToken);

            if (!result.Saved)
            {
                Report(Strings.RemoteFailedTitle, result.Message ?? string.Empty, InfoBarSeverity.Error);

                return;
            }

            // What was saved is what was typed, tidied up.
            Show(typed);
            Password = string.Empty;
            RefreshStatus();

            string outcome = result.Message ?? StatusText;
            string? warning = Messages.RemoteImported(import);
            string? unread = IsRemoteInUse ? await _switcher.ReloadAsync(cancellationToken) : null;

            // One report: the info bar shows the last one only.
            Report(
                Strings.RemoteSavedTitle,
                string.Join(' ', new[] { outcome, warning, unread }.Where(sentence => sentence is not null)),
                unread is not null
                    ? InfoBarSeverity.Error
                    : result.PasswordRemembered && warning is null ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The settings file could not be written.
            _logger.LogFailure(exception, "Saving the remote connection");
            Report(Strings.RemoteFailedTitle, exception.Message, InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnRemoveAsync(CancellationToken cancellationToken)
    {
        bool confirmed = await Dialogs.ConfirmAsync(
            _dialogs,
            Strings.RemoteRemoveTitle,
            Strings.RemoteRemoveMessage,
            Strings.RemoveRemote);

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;

        try
        {
            if (IsRemoteInUse)
            {
                await _switcher.FlushAsync(cancellationToken);
            }

            await _remote.RemoveAsync(cancellationToken);
            Clear();

            if (IsRemoteInUse)
            {
                // It fails, for want of a connection, and leaves no lists: that is what was asked for.
                await _switcher.ReloadAsync(cancellationToken);
            }
        }
        catch (SecretStoreException exception)
        {
            // The connection stays, so that Remove can be tried again.
            _logger.LogFailure(exception, "Removing the kept password");
            Report(Strings.DatabaseHeader, Messages.RemoteNotRemoved(exception.Message), InfoBarSeverity.Error);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogFailure(exception, "Removing the remote connection");
            Report(Strings.DatabaseHeader, exception.Message, InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Clear()
    {
        ForgetTypedSecrets();
        RefreshStatus();
    }

    private void Show(RemoteDatabaseSettings settings)
    {
        ProfileName = settings.ProfileName;
        Rewrite(PostgresConnectionString.ToTemplate(settings));
    }

    /// <summary>
    /// Reads the connection string, and reports it when it cannot be understood.
    /// </summary>
    /// <param name="title">The report's title.</param>
    /// <returns>What it says, or <see langword="null"/>. Its password, if any, is in the password box by then.</returns>
    private PostgresConnectionImport? Read(string title)
    {
        if (!PostgresConnectionString.TryParse(ConnectionText, out PostgresConnectionImport? import, out string? problem))
        {
            Report(title, problem, InfoBarSeverity.Error);

            return null;
        }

        if (import.Password is not null)
        {
            // Typed one character at a time, so that nothing took it out of the text before.
            TakeOver(import);
        }

        return import;
    }

    /// <summary>
    /// Moves a password from the connection string to its own box.
    /// </summary>
    private void TakeOver(PostgresConnectionImport import)
    {
        if (import.Password is not null)
        {
            Password = import.Password;
        }

        Rewrite(PostgresConnectionString.ToTemplate(import.Settings));
    }

    private void Rewrite(string text)
    {
        _isRewriting = true;

        try
        {
            ConnectionText = text;
        }
        finally
        {
            _isRewriting = false;
        }
    }

    private void RefreshStatus()
    {
        OnPropertyChanged(nameof(IsConfigured));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(PasswordPlaceholder));
        RemoveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Shows an outcome in the info bar, without waiting for the user to close it: the form would stay
    /// busy until then.
    /// </summary>
    private void Report(string title, string message, InfoBarSeverity severity)
        => _infoBar.Announce(title, message, severity);
}
