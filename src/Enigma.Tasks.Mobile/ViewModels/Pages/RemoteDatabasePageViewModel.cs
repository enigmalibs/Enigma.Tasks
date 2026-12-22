using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Remote database page: the connection's form, its test and its removal.
/// </summary>
/// <remarks>
/// The password only passes through here: it is never read back into its box, which is emptied once the
/// connection is saved or the page is left. An empty box means "the password already known".
/// </remarks>
public sealed class RemoteDatabasePageViewModel : ObservableObject
{
    private readonly IRemoteDatabaseService _remote;
    private readonly INotificationService _notifications;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="remote">The connection.</param>
    /// <param name="notifications">Where an outcome is reported.</param>
    /// <param name="dialogs">Asks before the connection is removed.</param>
    /// <param name="navigation">Goes back once there is nothing left to do here.</param>
    public RemoteDatabasePageViewModel(
        IRemoteDatabaseService remote,
        INotificationService notifications,
        IDialogService dialogs,
        INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(remote);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);

        _remote = remote;
        _notifications = notifications;
        _dialogs = dialogs;
        _navigation = navigation;

        FillCommand = new RelayCommand(OnFill, () => !IsBusy);
        TestCommand = new AsyncRelayCommand(OnTestAsync, () => !IsBusy);
        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => !IsBusy);
        RemoveCommand = new AsyncRelayCommand(OnRemoveAsync, () => !IsBusy && IsConfigured);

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
    /// Gets a value indicating whether a test, a save or a removal is running.
    /// </summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                FillCommand.NotifyCanExecuteChanged();
                TestCommand.NotifyCanExecuteChanged();
                SaveCommand.NotifyCanExecuteChanged();
                RemoveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a connection is saved.
    /// </summary>
    public bool IsConfigured => _remote.Current is not null;

    /// <summary>
    /// Gets what is saved, in a sentence.
    /// </summary>
    public string StatusText => _remote.Current is { } saved
        ? Summarise(saved) + ". " +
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

    private void OnFill()
    {
        if (!PostgresConnectionString.TryParse(ConnectionText, out PostgresConnectionImport? import, out string? problem))
        {
            _notifications.Show(problem);

            return;
        }

        Show(import.Settings);
        Password = import.Password ?? string.Empty;

        // It holds the password in clear, and has served its purpose.
        ConnectionText = string.Empty;

        string warning = Warn(import);

        if (warning.Length > 0)
        {
            _notifications.Show(warning);
        }
    }

    /// <summary>
    /// Says what to know about a pasted string: a server it does not check, and the parameters left out.
    /// </summary>
    private static string Warn(PostgresConnectionImport import)
    {
        string notChecked = import.ChecksServerIdentity ? string.Empty : Strings.RemoteServerNotChecked;
        string ignored = import.Ignored.Count == 0
            ? string.Empty
            : string.Format(CultureInfo.CurrentCulture, Strings.RemoteIgnored, string.Join(", ", import.Ignored));

        // A notification replaces the one before: both have to be in the same one.
        return (notChecked + " " + ignored).Trim();
    }

    private async Task OnTestAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            RemoteConnectionResult result = await _remote.TestAsync(Read(), Password, cancellationToken);

            _notifications.Show(result.Message);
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
                _notifications.Show(result.Message ?? Strings.RemoteFailed);

                return;
            }

            // What was saved is what was typed, tidied up.
            Show(typed);
            Password = string.Empty;
            RefreshStatus();
            _notifications.Show(result.Message ?? Strings.RemoteSaved);
            await _navigation.GoBackAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The settings file could not be written.
            _notifications.Show(exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnRemoveAsync(CancellationToken cancellationToken)
    {
        bool confirmed = await _dialogs.ConfirmAsync(
            Strings.RemoteRemoveTitle,
            Strings.RemoteRemoveMessage,
            Strings.RemoveRemote,
            destructive: true,
            cancellationToken);

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;

        try
        {
            await _remote.RemoveAsync(cancellationToken);
            Clear();
            await _navigation.GoBackAsync();
        }
        catch (SecretStoreException exception)
        {
            // The connection stays, so that Remove can be tried again.
            _notifications.Show(string.Format(CultureInfo.CurrentCulture, Strings.RemoteNotRemoved, exception.Message));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _notifications.Show(exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Says which connection is saved, in a few words.
    /// </summary>
    /// <param name="settings">The connection.</param>
    /// <returns>Its user, server and database.</returns>
    internal static string Summarise(RemoteDatabaseSettings settings)
        => string.Format(CultureInfo.CurrentCulture, Strings.RemoteSummary, settings.Username, settings.Host, settings.Database);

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
}
