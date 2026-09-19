using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.App.Navigation;
using Enigma.Tasks.App.Resources;
using Enigma.Tasks.App.Services;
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

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="shell">The navigation rail.</param>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="infoBar">Where a problem is reported.</param>
    public MainWindowViewModel(IShellNavigation shell, IActiveListService lists, IInfoBarService infoBar)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(infoBar);

        _shell = shell;
        _lists = lists;
        _infoBar = infoBar;

        _lists.CurrentChanged += (_, _) => OnPropertyChanged(nameof(WindowTitle));
        _lists.SaveFailed += OnSaveFailed;
    }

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
