using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Settings page's database card: which database the lists are in, and the way to the remote one's form.
/// </summary>
public sealed class DatabaseViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly IDatabaseSwitcher _switcher;
    private readonly INotificationService _notifications;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which remote connection is saved.</param>
    /// <param name="switcher">Says which database is in use, and changes it.</param>
    /// <param name="navigation">Opens the Remote database page.</param>
    /// <param name="notifications">Where a database that cannot be read is reported.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public DatabaseViewModel(
        ISettingsService settings,
        IDatabaseSwitcher switcher,
        INavigationService navigation,
        INotificationService notifications,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(background);

        _settings = settings;
        _switcher = switcher;
        _notifications = notifications;
        _background = background;
        UseRemote = IsRemoteInUse;

        RemoteDatabaseCommand = new AsyncRelayCommand(token => navigation.PushAsync(ShellPage.RemoteDatabase, token));

        // Changed is raised on whichever thread wrote the file.
        _settings.Changed += (_, _) => Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(RemoteSummary)));
    }

    /// <summary>
    /// Gets or sets a value indicating whether the lists are in the remote database. Setting it takes effect
    /// at once, connection or not: the way to the form that would repair the connection is only shown while
    /// it is on.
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
    /// Gets a value indicating whether the other database is being read.
    /// </summary>
    public bool IsSwitching { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets which remote connection is saved, if any.
    /// </summary>
    public string RemoteSummary => _settings.Current.RemoteDatabase is { } remote
        ? RemoteDatabasePageViewModel.Summarise(remote)
        : Strings.RemoteNotSetUp;

    /// <summary>Gets the command that opens the Remote database page.</summary>
    public AsyncRelayCommand RemoteDatabaseCommand { get; }

    /// <summary>
    /// Gets the change of database that was started last, which a property setter cannot wait for.
    /// </summary>
    internal Task LastSwitch { get; private set; } = Task.CompletedTask;

    private bool IsRemoteInUse => _switcher.Current == DatabaseKind.Remote;

    private async Task SwitchAsync(DatabaseKind kind)
    {
        IsSwitching = true;

        try
        {
            string? problem = await _switcher.UseAsync(kind);

            // Without a connection yet, the page already says that it is not set up.
            if (problem is not null && (kind == DatabaseKind.Local || _settings.Current.RemoteDatabase is not null))
            {
                _notifications.Show(problem);
            }
        }
        finally
        {
            IsSwitching = false;
        }
    }
}
