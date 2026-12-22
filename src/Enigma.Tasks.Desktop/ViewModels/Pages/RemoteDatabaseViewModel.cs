using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The Settings page's form for the connection to a remote database.
/// </summary>
/// <remarks>
/// The password only passes through here: it is never read back into its box, which is emptied once the
/// connection is saved or the page is left. An empty box means "the password already known".
/// </remarks>
public sealed class RemoteDatabaseViewModel : ViewModelBase
{
    private readonly IRemoteDatabaseService _remote;
    private readonly IInfoBarService _infoBar;
    private readonly IContentDialogService _dialogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="remote">The connection.</param>
    /// <param name="infoBar">Where an outcome is reported.</param>
    /// <param name="dialogs">Asks before the connection is removed.</param>
    public RemoteDatabaseViewModel(
        IRemoteDatabaseService remote,
        IInfoBarService infoBar,
        IContentDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(remote);
        ArgumentNullException.ThrowIfNull(infoBar);
        ArgumentNullException.ThrowIfNull(dialogs);

        _remote = remote;
        _infoBar = infoBar;
        _dialogs = dialogs;

        FillCommand = new RelayCommand(OnFill, () => IsNotBusy);
        TestCommand = new AsyncRelayCommand(OnTestAsync, () => IsNotBusy);
        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => IsNotBusy);
        RemoveCommand = new AsyncRelayCommand(OnRemoveAsync, () => IsNotBusy && IsConfigured);

        Show(remote.Current ?? new RemoteDatabaseSettings());
    }

    /// <summary>
    /// Gets or sets a pasted connection string, which <see cref="FillCommand"/> spreads over the fields.
    /// </summary>
    public string ConnectionText { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets or sets the server's host name.</summary>
    public string Host { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets or sets the server's port, as typed.</summary>
    public string Port { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets or sets the database's name.</summary>
    public string Database { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets or sets the user name.</summary>
    public string Username { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets or sets the password, as typed; empty means the one already known.</summary>
    public string Password { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets or sets further parameters, in Npgsql's syntax.</summary>
    public string Parameters { get; set => SetProperty(ref field, value); } = string.Empty;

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

    /// <summary>Gets the command that spreads the pasted string over the fields.</summary>
    public RelayCommand FillCommand { get; }

    /// <summary>Gets the command that tries the connection out, saving nothing.</summary>
    public AsyncRelayCommand TestCommand { get; }

    /// <summary>Gets the command that saves the connection.</summary>
    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Gets the command that forgets the connection, after asking.</summary>
    public AsyncRelayCommand RemoveCommand { get; }

    /// <summary>
    /// Empties the boxes that hold a secret, and leaves the others as they are.
    /// </summary>
    /// <remarks>
    /// Called when the page is left: this form lives as long as the application, and a password that was only
    /// tested, or a string that was only pasted, would still be there on the next visit.
    /// </remarks>
    public void ForgetTypedSecrets()
    {
        ConnectionText = string.Empty;
        Password = string.Empty;
    }

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        FillCommand.NotifyCanExecuteChanged();
        TestCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
    }

    private void OnFill()
    {
        if (!PostgresConnectionString.TryParse(ConnectionText, out PostgresConnectionImport? import, out string? problem))
        {
            Report(Strings.RemoteHeader, problem, InfoBarSeverity.Error);

            return;
        }

        Show(import.Settings);
        Password = import.Password ?? string.Empty;

        // It holds the password in clear, and has served its purpose.
        ConnectionText = string.Empty;

        if (Messages.RemoteImported(import) is { } warning)
        {
            Report(Strings.RemoteHeader, warning, InfoBarSeverity.Warning);
        }
    }

    private async Task OnTestAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            RemoteConnectionResult result = await _remote.TestAsync(Read(), Password, cancellationToken);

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
            RemoteDatabaseSettings typed = Read();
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
            Report(
                Strings.RemoteSavedTitle,
                result.Message ?? StatusText,
                result.PasswordRemembered ? InfoBarSeverity.Success : InfoBarSeverity.Warning);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The settings file could not be written.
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
            await _remote.RemoveAsync(cancellationToken);
            Clear();
        }
        catch (SecretStoreException exception)
        {
            // The connection stays, so that Remove can be tried again.
            Report(Strings.RemoteHeader, Messages.RemoteNotRemoved(exception.Message), InfoBarSeverity.Error);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Report(Strings.RemoteHeader, exception.Message, InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Clear()
    {
        Show(new RemoteDatabaseSettings());
        ForgetTypedSecrets();
        RefreshStatus();
    }

    private void Show(RemoteDatabaseSettings settings)
    {
        Host = settings.Host;
        Port = settings.Port.ToString(CultureInfo.InvariantCulture);
        Database = settings.Database;
        Username = settings.Username;
        Parameters = settings.Parameters ?? string.Empty;
    }

    private RemoteDatabaseSettings Read()
    {
        string parameters = Parameters.Trim();

        return new RemoteDatabaseSettings
        {
            Host = Host.Trim(),

            // 0 is no port, which the service reports along with everything else it checks.
            Port = int.TryParse(Port.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int port) ? port : 0,
            Database = Database.Trim(),
            Username = Username.Trim(),
            Parameters = parameters.Length == 0 ? null : parameters,
        };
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
        => _ = _infoBar.ShowAsync(bar =>
        {
            bar.Title = title;
            bar.Message = message;
            bar.Severity = severity;
        });
}
