using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Remote database page: the connection's form, its test and its removal.
/// </summary>
/// <remarks>
/// The connection is one string, shown with <c>%password%</c> where the password goes. The password only
/// passes through here: one that is pasted with the string moves to its own, masked box, which is emptied
/// once the connection is saved or the page is left. An empty box means "the password already known".
/// </remarks>
public sealed class RemoteDatabasePageViewModel : ObservableObject, ILeavable
{
    private readonly ConnectionEditor _connection;
    private readonly INotificationService _notifications;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly ILogger<RemoteDatabasePageViewModel> _logger;
    private bool _isRewriting;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="connection">The connection.</param>
    /// <param name="notifications">Where an outcome is reported.</param>
    /// <param name="dialogs">Asks before the connection is removed.</param>
    /// <param name="navigation">Goes back once there is nothing left to do here.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public RemoteDatabasePageViewModel(
        ConnectionEditor connection,
        INotificationService notifications,
        IDialogService dialogs,
        INavigationService navigation,
        ILogger<RemoteDatabasePageViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(logger);

        _connection = connection;
        _logger = logger;
        _notifications = notifications;
        _dialogs = dialogs;
        _navigation = navigation;

        TestCommand = new AsyncRelayCommand(OnTestAsync, () => !IsBusy);
        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => !IsBusy);
        RemoveCommand = new AsyncRelayCommand(OnRemoveAsync, () => !IsBusy && IsConfigured);

        Show(connection.Current ?? new RemoteDatabaseSettings());
    }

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
                string warning = Warn(import);

                if (warning.Length > 0)
                {
                    _notifications.Show(warning);
                }
            }
        }
    } = string.Empty;

    /// <summary>Gets or sets the password, as typed; empty means the one already known.</summary>
    public string Password { get; set => SetProperty(ref field, value); } = string.Empty;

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
                TestCommand.NotifyCanExecuteChanged();
                SaveCommand.NotifyCanExecuteChanged();
                RemoveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a connection is saved.
    /// </summary>
    public bool IsConfigured => _connection.Current is not null;

    /// <summary>
    /// Gets what is saved, in a sentence.
    /// </summary>
    public string StatusText => _connection.Current is { } saved
        ? Summarise(saved) + ". " +
            (saved.PasswordSaved ? Strings.RemotePasswordKept : Strings.RemotePasswordNotKept)
        : Strings.RemoteNotSetUp;

    /// <summary>
    /// Gets what the empty password box says.
    /// </summary>
    public string PasswordPlaceholder
        => _connection.Current is { PasswordSaved: true } ? Strings.RemotePasswordKeep : string.Empty;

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
        Show(_connection.Current ?? new RemoteDatabaseSettings());
    }

    /// <summary>
    /// Says what to know about a connection string: a server it does not check, and the parameters left out.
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

    /// <inheritdoc />
    public void OnLeft() => TestCommand.Cancel();

    private async Task OnTestAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            if (Read() is not { } import)
            {
                return;
            }

            RemoteConnectionResult result = await _connection.TestAsync(import.Settings, Password, cancellationToken);

            _notifications.Show(result.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page was left before the server answered: there is nobody left to tell.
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
                _notifications.Show(unnamed);

                return;
            }

            if (Read() is not { } import)
            {
                return;
            }

            RemoteDatabaseSettings typed = import.Settings with { ProfileName = ProfileName.Trim() };
            RemoteSaveResult result = await _connection.SaveAsync(typed, Password, cancellationToken);

            if (!result.Saved)
            {
                _notifications.Show(result.Message ?? Strings.RemoteFailed);

                return;
            }

            // What was saved is what was typed, tidied up.
            Show(typed);
            Password = string.Empty;
            RefreshStatus();


            // A notification replaces the one before: everything has to be in the same one.
            _notifications.Show(string.Join(
                ' ',
                new[] { result.Message ?? Strings.RemoteSaved, Warn(import), result.Unread }.Where(sentence => !string.IsNullOrEmpty(sentence))));
            await _navigation.GoBackAsync(ShellTab.Settings);
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            // The settings file could not be written.
            _logger.LogFailure(exception, "Saving the remote connection");
            _notifications.Show(exception.Explanation);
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
            await _connection.RemoveAsync(cancellationToken);
            Clear();
            await _navigation.GoBackAsync(ShellTab.Settings);
        }
        catch (SecretStoreException exception)
        {
            // The connection stays, so that Remove can be tried again.
            _logger.LogFailure(exception, "Removing the kept password");
            _notifications.Show(string.Format(CultureInfo.CurrentCulture, Strings.RemoteNotRemoved, exception.Explanation));
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Removing the remote connection");
            _notifications.Show(exception.Explanation);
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
    /// <returns>What it says, or <see langword="null"/>. Its password, if any, is in the password box by then.</returns>
    private PostgresConnectionImport? Read()
    {
        if (!PostgresConnectionString.TryParse(ConnectionText, out PostgresConnectionImport? import, out string? problem))
        {
            _notifications.Show(problem);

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
}
