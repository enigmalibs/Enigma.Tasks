using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.ViewModels;

/// <summary>
/// Backs the shell around the pages: the dialog overlay, the snackbar, and the one-time
/// start-up work that has somewhere to report a problem only once the shell is on screen.
/// </summary>
public sealed class ShellViewModel : ObservableObject
{
    private readonly Library _library;
    private readonly INavigationService _navigation;
    private readonly Reconnector _reconnector;
    private readonly ServerStatus _status;
    private readonly BackgroundTasks _background;
    private readonly ILogger<ShellViewModel> _logger;
    private Task? _initialization;
    private bool _isPaused;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="library">The lists and the catalogs, read when the application starts.</param>
    /// <param name="dialog">The dialog overlay's state.</param>
    /// <param name="notifications">The snackbar's state.</param>
    /// <param name="navigation">Leaves the page of a list that is gone.</param>
    /// <param name="reconnector">Reads the lists again while the server does not answer.</param>
    /// <param name="status">Says whether it does.</param>
    /// <param name="background">Watches what is not waited for.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public ShellViewModel(
        Library library,
        DialogService dialog,
        NotificationService notifications,
        INavigationService navigation,
        Reconnector reconnector,
        ServerStatus status,
        BackgroundTasks background,
        ILogger<ShellViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(reconnector);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(logger);

        _library = library;
        _logger = logger;
        _background = background;
        Dialog = dialog;
        Notifications = notifications;
        _navigation = navigation;
        _reconnector = reconnector;
        _status = status;
        TryAgainCommand = new AsyncRelayCommand(OnTryAgainAsync);

        // Raised on whichever thread talked to the server.
        _status.Changed += (_, _) => Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(IsOffline)));
    }

    /// <summary>
    /// Gets the dialog overlay's state.
    /// </summary>
    public DialogService Dialog { get; }

    /// <summary>
    /// Gets the snackbar's state.
    /// </summary>
    public NotificationService Notifications { get; }

    /// <summary>
    /// Gets a value indicating whether the lists on screen are those of the copy, because the remote database gives no
    /// answer.
    /// </summary>
    public bool IsOffline => _status.IsOffline;

    /// <summary>
    /// Gets the command that asks the remote database again, and says why when it still gives no answer.
    /// </summary>
    public AsyncRelayCommand TryAgainCommand { get; }

    /// <summary>
    /// Brings in what an earlier version left, reads the lists for the first time, and reports whatever went wrong on
    /// the way. Runs once per process, however many times the activity — and so the shell — is re-created: every later
    /// call returns the first call's task, so whoever awaits it waits for the lists to be there.
    /// </summary>
    /// <remarks>
    /// The lists of a server are those this phone kept, when it has any: the server is then asked without anybody
    /// waiting for it.
    /// </remarks>
    /// <param name="settingsWarning">What reading the settings reported, if anything.</param>
    /// <param name="cancellationToken">Stops waiting for them, and leaves them to whoever else waits.</param>
    /// <returns>A task that completes once the lists are loaded.</returns>
    public Task InitializeAsync(string? settingsWarning = null, CancellationToken cancellationToken = default)
        => (_initialization ??= InitializeCoreAsync(settingsWarning)).WaitAsync(cancellationToken);

    /// <summary>
    /// Reads the lists and the catalogs again, as somebody else may have left them while the application
    /// was in the background. Does nothing until they have been read a first time.
    /// </summary>
    /// <param name="cancellationToken">Leaves them as they are.</param>
    /// <returns>A task that completes once they are up to date, or the failure is shown.</returns>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (_initialization is { IsCompleted: true })
        {
            await TryReadAgainAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Goes on asking a server that does not answer, as the application is looked at again.
    /// </summary>
    public void Resume()
    {
        _isPaused = false;

        if (_initialization is { IsCompleted: true })
        {
            _reconnector.Start(ReadAgainAsync);
        }
    }

    /// <summary>
    /// Stops asking a server that does not answer while the application is in the background.
    /// </summary>
    public void Pause()
    {
        _isPaused = true;
        _reconnector.Stop();
    }

    private async Task OnTryAgainAsync(CancellationToken cancellationToken)
    {
        // The strip goes away when it works. When it does not, somebody asked, and wants to know.
        if (await TryReadAgainAsync(cancellationToken) && _status.Reason is { } reason)
        {
            Notifications.Show(Format(Strings.StillOffline, reason));
        }
    }

    /// <summary>
    /// Reads everything again, and shows what stops it.
    /// </summary>
    /// <returns><see langword="false"/> when a message says that there is nothing to show.</returns>
    private async Task<bool> TryReadAgainAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ReadAgainAsync(cancellationToken);

            return true;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Reading the lists");
            Notifications.Show(Format(Strings.LoadFailed, exception.Explanation));

            return false;
        }
    }

    private async Task ReadAgainAsync(CancellationToken cancellationToken)
    {
        foreach (IActiveListService source in new[] { _library.Lists, _library.Catalogs })
        {
            bool wasOpen = source.Current is not null;
            await source.RefreshAsync(cancellationToken);
            await LeaveWhatIsGoneAsync(source, wasOpen);
        }
    }

    private async Task InitializeCoreAsync(string? settingsWarning)
    {
        _library.SaveFailed += OnSaveFailed;

        if (settingsWarning is not null)
        {
            Notifications.Show(settingsWarning);
        }

        try
        {
            // One report for both kinds: the snackbar shows one message at a time, and an earlier
            // version's catalog file is a list file.
            Report(await _library.LoadAsync());
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Reading the lists");
            Notifications.Show(Format(Strings.LoadFailed, exception.Explanation));
        }

        if (!_isPaused)
        {
            _reconnector.Start(ReadAgainAsync);
        }

        if (_library.IsKept)
        {
            // Not waited for: the lists are there to work with, and whoever waits for them has them.
            _background.Watch(ReadAgainAsync(CancellationToken.None));
        }
    }

    private void Report(IReadOnlyList<WorkspaceProblem> problems)
    {
        switch (problems.Count)
        {
            case 0:
                return;

            case 1:
                Notifications.Show(Format(Strings.OneFileUnreadable, Path.GetFileName(problems[0].Path), problems[0].Message));
                return;

            default:
                Notifications.Show(Strings.SomeFilesUnreadable(problems.Count));
                return;
        }
    }

    /// <summary>
    /// Reports a save that did not happen. The scheduler raises this on the thread the write ran on,
    /// so it is marshalled; <c>Post</c> rather than <c>Invoke</c>, because the flush on the way to the
    /// background can be waiting on that very thread.
    /// </summary>
    private void OnSaveFailed(object? sender, WorkspaceSaveFailedEventArgs e)
    {
        // Here and not with the report: Android may end the process before there is anybody to report to.
        _logger.LogFailure(e.Exception, "Saving a list");

        Dispatcher.UIThread.Post(() => _background.Watch(ReportSaveFailureAsync(sender, e)));
    }

    private async Task ReportSaveFailureAsync(object? sender, WorkspaceSaveFailedEventArgs e)
    {
        if (e.Exception is not ListChangedElsewhereException refusal || sender is not IActiveListService source)
        {
            Notifications.Show(Format(Strings.SaveFailed, e.Entry.List.Name, e.Exception.Explanation));

            return;
        }

        bool wasOpen = source.Current is not null;
        Notifications.Show(await source.ReloadAfterAsync(refusal, _logger));
        await LeaveWhatIsGoneAsync(source, wasOpen);
    }

    /// <summary>
    /// Sends a tab back to its first page when what was open in it before a read is not there any more:
    /// its page has nothing left to show.
    /// </summary>
    private Task LeaveWhatIsGoneAsync(IActiveListService source, bool wasOpen)
        => wasOpen && source.Current is null
            ? _navigation.ResetToAsync(ReferenceEquals(source, _library.Catalogs) ? ShellPage.Catalogs : ShellPage.Lists)
            : Task.CompletedTask;

    private static string Format(string format, params object[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
