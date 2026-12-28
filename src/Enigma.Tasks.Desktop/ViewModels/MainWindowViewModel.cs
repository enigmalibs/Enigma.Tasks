using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.ViewModels;

/// <summary>
/// The window: the rail, the page, and the title that says which list is open.
/// </summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly IShellNavigation _shell;
    private readonly Library _library;
    private readonly IListActions _actions;
    private readonly IInfoBarService _infoBar;
    private readonly Reconnector _reconnector;
    private readonly ServerStatus _status;
    private readonly BackgroundTasks _background;
    private readonly ILogger<MainWindowViewModel> _logger;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="shell">The navigation rail.</param>
    /// <param name="library">The lists and the catalogs, read when the application starts.</param>
    /// <param name="actions">Everything that changes the workspace, for the window's file drop.</param>
    /// <param name="infoBar">Where a problem is reported.</param>
    /// <param name="reconnector">Reads the lists again while the server does not answer.</param>
    /// <param name="status">Says whether it does.</param>
    /// <param name="background">Watches what is not waited for.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public MainWindowViewModel(
        IShellNavigation shell,
        Library library,
        IListActions actions,
        IInfoBarService infoBar,
        Reconnector reconnector,
        ServerStatus status,
        BackgroundTasks background,
        ILogger<MainWindowViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(infoBar);
        ArgumentNullException.ThrowIfNull(reconnector);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(logger);

        _shell = shell;
        _logger = logger;
        _background = background;
        _library = library;
        _infoBar = infoBar;
        _reconnector = reconnector;
        _status = status;
        _actions = actions;

        NewListCommand = new AsyncRelayCommand(OnNewListAsync);
        ImportFileCommand = new AsyncRelayCommand(OnImportFileAsync);
        ExportJsonCommand = new AsyncRelayCommand(token => ExportAsync(ListFormat.Json, token));
        ExportMarkdownCommand = new AsyncRelayCommand(token => ExportAsync(ListFormat.Markdown, token));
        RefreshCommand = new AsyncRelayCommand(OnRefreshAsync);

        _library.Lists.CurrentChanged += (_, _) => OnPropertyChanged(nameof(WindowTitle));
        _library.SaveFailed += OnSaveFailed;

        // Raised on whichever thread talked to the server.
        _status.Changed += (_, _) => Dispatcher.UIThread.Post(ShowStatus);
    }

    /// <summary>Gets the command behind Ctrl+N: a new list, opened.</summary>
    public AsyncRelayCommand NewListCommand { get; }

    /// <summary>Gets the command behind Ctrl+O: read a list from a file.</summary>
    public AsyncRelayCommand ImportFileCommand { get; }

    /// <summary>Gets the command behind Ctrl+S: write the open list somewhere as JSON.</summary>
    public AsyncRelayCommand ExportJsonCommand { get; }

    /// <summary>Gets the command behind Ctrl+Shift+S: write the open list somewhere as Markdown.</summary>
    public AsyncRelayCommand ExportMarkdownCommand { get; }

    /// <summary>
    /// Gets the command behind F5, and behind the button of the offline strip: read the lists and the catalogs again, and
    /// say why when the remote database gives no answer.
    /// </summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Gets the navigation service the rail and the content area bind to.
    /// </summary>
    public INavigationService Navigation => _shell.Service;

    /// <summary>
    /// Gets a value indicating whether the lists on screen are those of the copy, because the remote database gives no
    /// answer.
    /// </summary>
    public bool IsOffline => _status.IsOffline;

    /// <summary>
    /// Gets what the strip above the page says then, the reason included; nothing otherwise.
    /// </summary>
    public string OfflineText => _status.Reason is { } reason ? Messages.Offline(reason) : string.Empty;

    /// <summary>
    /// Gets the label of the strip's button.
    /// </summary>
    public string TryAgainLabel => Strings.TryAgain;

    /// <summary>
    /// Gets the window title: the open list, then the application's name.
    /// </summary>
    public string WindowTitle => _library.Lists.Current is { } entry
        ? string.Create(CultureInfo.CurrentCulture, $"{entry.List.Name} — {Strings.AppName}")
        : Strings.AppName;

    /// <summary>
    /// Says everything on screen in the current language, after it was changed.
    /// </summary>
    public void ShowLanguage()
    {
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(OfflineText));
        OnPropertyChanged(nameof(TryAgainLabel));
        _shell.ShowLanguage();
    }

    /// <summary>
    /// Reads the lists, reports whatever could not be imported, and shows the first page. The lists of a server are
    /// those this computer kept, when it has any; then the server is asked.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>A task that completes once the lists are up to date. The shell is usable before that.</returns>
    /// <remarks>
    /// Run once, when the window opens. It is deliberately not constructor work: reading a
    /// database is I/O, and a container that does I/O while resolving is a container that can
    /// fail in a place with nowhere to show the failure.
    /// </remarks>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<WorkspaceProblem> problems = [];
        ShellPage first = ShellPage.Lists;

        try
        {
            problems = await _library.LoadAsync(cancellationToken);

            // Open on the list if there is one, and on the library when there is not: an empty
            // checklist page would be a dead end on first run.
            first = _library.Lists.Current is null ? ShellPage.Lists : ShellPage.Checklist;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Reading the lists");
            _infoBar.Announce(Strings.LoadFailedTitle, exception.Explanation, InfoBarSeverity.Error);
        }
        finally
        {
            // Whatever happened: a window without a page has no way out, not even to the settings.
            _shell.Start(first);
        }

        if (problems.Count > 0)
        {
            _infoBar.Announce(Strings.WorkspaceProblemTitle, Describe(problems), InfoBarSeverity.Warning);
        }

        _reconnector.Start(_library.RefreshAsync);

        if (_library.IsKept)
        {
            await TryRefreshAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Adds the files dropped on the window to the lists, and shows the last one.
    /// </summary>
    /// <param name="paths">The dropped files.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>How many lists were added.</returns>
    public async Task<int> ImportDroppedAsync(
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken = default)
    {
        int added = await _actions.ImportPathsAsync(paths, cancellationToken);

        if (added > 0)
        {
            _shell.GoTo(ShellPage.Checklist);
        }

        return added;
    }

    private async Task OnNewListAsync(CancellationToken cancellationToken)
    {
        if (await _actions.CreateAsync(Strings.NewListName, cancellationToken) is not null)
        {
            _shell.GoTo(ShellPage.Checklist);
        }
    }

    private async Task OnImportFileAsync(CancellationToken cancellationToken)
    {
        if (await _actions.ImportFromFileAsync(cancellationToken) is not null)
        {
            _shell.GoTo(ShellPage.Checklist);
        }
    }

    /// <summary>
    /// Writes the open list out. The lists themselves are saved automatically, so Ctrl+S is free
    /// to mean what a user actually wants from it here: a copy of this list, somewhere they
    /// choose.
    /// </summary>
    /// <param name="format">Which format to write.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once the file is written or the dialog dismissed.</returns>
    private async Task ExportAsync(ListFormat format, CancellationToken cancellationToken)
    {
        if (_library.Lists.Current is { } entry)
        {
            await _actions.ExportAsync(entry, format, cancellationToken);
        }
    }

    private async Task OnRefreshAsync(CancellationToken cancellationToken)
    {
        // The strip was there already: whoever asked wants to know that something was tried.
        if (await TryRefreshAsync(cancellationToken) && _status.Reason is { } reason)
        {
            _infoBar.Announce(Strings.StillOfflineTitle, reason, InfoBarSeverity.Warning);
        }
    }

    /// <summary>
    /// Reads everything again, and reports what stops it.
    /// </summary>
    /// <returns><see langword="false"/> when it was reported that there is nothing to show.</returns>
    private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _library.RefreshAsync(cancellationToken);

            return true;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Reading the lists");
            _infoBar.Announce(Strings.LoadFailedTitle, exception.Explanation, InfoBarSeverity.Error);

            return false;
        }
    }

    private void ShowStatus()
    {
        OnPropertyChanged(nameof(IsOffline));
        OnPropertyChanged(nameof(OfflineText));
    }

    private static string Describe(IReadOnlyList<WorkspaceProblem> problems)
    {
        WorkspaceProblem first = problems[0];
        string head = Messages.FileProblem(System.IO.Path.GetFileName(first.Path), first.Message);

        return problems.Count == 1
            ? head
            : Messages.MoreFiles(head, problems.Count - 1);
    }

    private void OnSaveFailed(object? sender, WorkspaceSaveFailedEventArgs e)
    {
        // Here and not with the report: a save that fails on the way out has nobody left to report to.
        _logger.LogFailure(e.Exception, "Saving a list");

        // The scheduler writes on a thread of its own; the InfoBar is a control, and the lists feed others.
        Dispatcher.UIThread.Post(() => _background.Watch(ReportSaveFailureAsync(sender, e)));
    }

    private async Task ReportSaveFailureAsync(object? sender, WorkspaceSaveFailedEventArgs e)
    {
        if (e.Exception is ListChangedElsewhereException refusal && sender is IActiveListService source)
        {
            string message = await source.ReloadAfterAsync(refusal, _logger);
            _infoBar.Announce(Strings.ChangedElsewhereTitle, message, InfoBarSeverity.Warning);

            return;
        }

        _infoBar.Announce(
            Strings.SaveFailedTitle,
            Messages.FileProblem(e.Entry.List.Name, e.Exception.Explanation),
            InfoBarSeverity.Error);
    }
}
