using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.App.Navigation;
using Enigma.Tasks.App.Resources;
using Enigma.Tasks.App.Services;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.App.ViewModels;

/// <summary>
/// The window: the rail, the page, and the title that says which list is open.
/// </summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly IShellNavigation _shell;
    private readonly IActiveListService _lists;
    private readonly IInfoBarService _infoBar;
    private readonly IListActions _actions;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="shell">The navigation rail.</param>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="infoBar">Where a problem is reported.</param>
    /// <param name="actions">Everything that changes the workspace, for the window's file drop.</param>
    public MainWindowViewModel(
        IShellNavigation shell,
        IActiveListService lists,
        IInfoBarService infoBar,
        IListActions actions)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(infoBar);
        ArgumentNullException.ThrowIfNull(actions);

        _shell = shell;
        _lists = lists;
        _infoBar = infoBar;
        _actions = actions;

        NewListCommand = new AsyncRelayCommand(OnNewListAsync);
        ImportFileCommand = new AsyncRelayCommand(OnImportFileAsync);
        ExportJsonCommand = new AsyncRelayCommand(() => ExportAsync(ListFormat.Json));
        ExportMarkdownCommand = new AsyncRelayCommand(() => ExportAsync(ListFormat.Markdown));

        _lists.CurrentChanged += (_, _) => OnPropertyChanged(nameof(WindowTitle));
        _lists.SaveFailed += OnSaveFailed;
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
    /// Gets the navigation service the rail and the content area bind to.
    /// </summary>
    public INavigationService Navigation => _shell.Service;

    /// <summary>
    /// Gets the window title: the open list, then the application's name.
    /// </summary>
    public string WindowTitle => _lists.Current is { } entry
        ? string.Create(CultureInfo.CurrentCulture, $"{entry.List.Name} — {Strings.AppName}")
        : Strings.AppName;

    /// <summary>
    /// Reads the workspace, reports whatever could not be read, and shows the first page.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>A task that completes once the shell is on screen and usable.</returns>
    /// <remarks>
    /// Run once, when the window opens. It is deliberately not constructor work: reading a
    /// folder is I/O, and a container that does I/O while resolving is a container that can
    /// fail in a place with nowhere to show the failure.
    /// </remarks>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<WorkspaceProblem> problems;

        try
        {
            problems = await _lists.ReloadAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await ReportAsync(Strings.WorkspaceProblemTitle, exception.Message, InfoBarSeverity.Error);
            _shell.Start(ShellPage.Lists);

            return;
        }

        // Open on the list if there is one, and on the library when there is not: an empty
        // checklist page would be a dead end on first run.
        _shell.Start(_lists.Current is null ? ShellPage.Lists : ShellPage.Checklist);

        if (problems.Count > 0)
        {
            await ReportAsync(Strings.WorkspaceProblemTitle, Describe(problems), InfoBarSeverity.Warning);
        }
    }

    /// <summary>
    /// Adds the files dropped on the window to the workspace, and shows the last one.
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

    private async Task OnNewListAsync()
    {
        if (await _actions.CreateAsync(Strings.NewListName) is not null)
        {
            _shell.GoTo(ShellPage.Checklist);
        }
    }

    private async Task OnImportFileAsync()
    {
        if (await _actions.ImportFromFileAsync() is not null)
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
    /// <returns>A task that completes once the file is written or the dialog dismissed.</returns>
    private async Task ExportAsync(ListFormat format)
    {
        if (_lists.Current is { } entry)
        {
            await _actions.ExportAsync(entry, format);
        }
    }

    private static string Describe(IReadOnlyList<WorkspaceProblem> problems)
    {
        WorkspaceProblem first = problems[0];
        string head = string.Create(
            CultureInfo.CurrentCulture,
            $"« {System.IO.Path.GetFileName(first.Path)} » : {first.Message}");

        return problems.Count == 1
            ? head
            : string.Create(CultureInfo.CurrentCulture, $"{head} (et {problems.Count - 1} autre(s) fichier(s))");
    }

    private void OnSaveFailed(object? sender, WorkspaceSaveFailedEventArgs e)
    {
        // The scheduler writes on a thread of its own, and the InfoBar is a control.
        Dispatcher.UIThread.Post(() => _ = ReportAsync(
            Strings.SaveFailedTitle,
            string.Create(CultureInfo.CurrentCulture, $"« {e.Entry.FileName} » : {e.Exception.Message}"),
            InfoBarSeverity.Error));
    }

    private async Task ReportAsync(string title, string message, InfoBarSeverity severity)
        => await _infoBar.ShowAsync(bar =>
        {
            bar.Title = title;
            bar.Message = message;
            bar.Severity = severity;
        });
}
