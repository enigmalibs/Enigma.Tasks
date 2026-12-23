using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IListActions"/>.
/// </summary>
/// <remarks>
/// Every method here ends the same way: the database and
/// <see cref="IActiveListService"/> agree, and the user has been told what happened. A failure is
/// reported and swallowed rather than thrown — none of these is an operation the application can
/// usefully crash over, and all of them are started by a deliberate click. Not sealed so
/// <see cref="CatalogActions"/> can do the same to the catalogs.
/// </remarks>
public class ListActions : IListActions
{
    private readonly IWorkspaceStore _store;
    private readonly IActiveListService _lists;
    private readonly IFilePicker _picker;
    private readonly IInfoBarService _infoBar;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The lists.</param>
    /// <param name="lists">What the application knows about.</param>
    /// <param name="picker">Asks the user for a path.</param>
    /// <param name="infoBar">Where the outcome is reported.</param>
    public ListActions(
        IWorkspaceStore store,
        IActiveListService lists,
        IFilePicker picker,
        IInfoBarService infoBar)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(infoBar);

        _store = store;
        _lists = lists;
        _picker = picker;
        _infoBar = infoBar;
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> CreateAsync(
        string? name = null,
        CancellationToken cancellationToken = default)
        => await StoreAsync(
            () => _store.CreateAsync(name ?? Strings.NewListName, cancellationToken),
            open: true,
            cancellationToken);

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> AddAsync(
        TaskList list,
        bool open = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        return await StoreAsync(() => _store.AddAsync(list, cancellationToken), open, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> ImportFromFileAsync(CancellationToken cancellationToken = default)
    {
        string? path = await _picker.PickListToOpenAsync(cancellationToken);

        // A cancelled picker is not an event: say nothing.
        return path is null ? null : await ImportOneAsync(path, report: true, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> ImportTextAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            WorkspaceEntry entry = await _store.ImportTextAsync(text, cancellationToken);
            await AdoptAsync(entry, cancellationToken);
            await ReportAsync(Strings.DoneTitle, ImportedMessage(entry), InfoBarSeverity.Success);

            return entry;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(Strings.ImportFailedTitle, exception.Message, InfoBarSeverity.Error);

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<int> ImportPathsAsync(
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);

        int added = 0;
        WorkspaceEntry? last = null;

        foreach (string path in paths)
        {
            // Reported one by one only when a single file was dropped; a dropped folderful that
            // half worked deserves one sentence, not one notification per file.
            WorkspaceEntry? entry = await ImportOneAsync(path, paths.Count == 1, cancellationToken);

            if (entry is not null)
            {
                added++;
                last = entry;
            }
        }

        if (added > 1)
        {
            await ReportAsync(Strings.DoneTitle, Messages.ImportedSeveral(added), InfoBarSeverity.Success);
        }

        if (last is not null)
        {
            await _lists.OpenAsync(last, cancellationToken);
        }

        return added;
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> DuplicateAsync(
        WorkspaceEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            WorkspaceEntry copy = await _store.DuplicateAsync(entry, cancellationToken);
            _lists.Track(copy);
            await ReportAsync(Strings.DoneTitle, Messages.Duplicated(copy), InfoBarSeverity.Success);

            return copy;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(Strings.SaveFailedTitle, exception.Message, InfoBarSeverity.Error);

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> RenameAsync(
        WorkspaceEntry entry,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            if (!await _store.RenameAsync(entry, name, cancellationToken))
            {
                return false;
            }

            _lists.Resort();

            // Reopened, so that whatever shows the open list's name reads it again.
            if (ReferenceEquals(_lists.Current, entry))
            {
                await _lists.OpenAsync(null, cancellationToken);
                await _lists.OpenAsync(entry, cancellationToken);
            }

            return true;
        }
        catch (ListChangedElsewhereException exception)
        {
            string message = await _lists.ReloadAfterAsync(exception, cancellationToken);
            await ReportAsync(Strings.ChangedElsewhereTitle, message, InfoBarSeverity.Warning);

            return false;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(Strings.SaveFailedTitle, exception.Message, InfoBarSeverity.Error);

            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        string name = entry.List.Name;

        // Somebody else's list is only left: it stays with them.
        bool isLeaving = !entry.Sharing.IsOwner;

        try
        {
            await _store.DeleteAsync(entry, cancellationToken);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(
                isLeaving ? Strings.ShareTitle : Strings.DeleteFailedTitle,
                exception.Message,
                InfoBarSeverity.Error);

            return false;
        }

        bool wasOpen = ReferenceEquals(_lists.Current, entry);
        _lists.Forget(entry);

        if (wasOpen)
        {
            await _lists.OpenAsync(_lists.Entries.Count > 0 ? _lists.Entries[0] : null, cancellationToken);
        }

        await ReportAsync(
            Strings.DoneTitle,
            isLeaving ? Messages.Left(name) : Messages.Deleted(name),
            InfoBarSeverity.Success);

        return true;
    }

    /// <inheritdoc />
    public async Task<string?> ExportAsync(
        WorkspaceEntry entry,
        ListFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        string extension = format == ListFormat.Markdown
            ? ListFileName.MarkdownExtension
            : ListFileName.JsonExtension;

        string? destination = await _picker.PickDestinationAsync(
            ListFileName.Suggest(entry.List.Name, extension),
            format,
            cancellationToken);

        if (destination is null)
        {
            return null;
        }

        try
        {
            string written = await _store.ExportAsync(entry.List, destination, format, cancellationToken);
            await ReportAsync(Strings.DoneTitle, Messages.Exported(written), InfoBarSeverity.Success);

            return written;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(Strings.ExportFailedTitle, exception.Message, InfoBarSeverity.Error);

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> ShareAsync(
        WorkspaceEntry entry,
        string userName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(userName);

        string list = entry.List.Name;
        ShareResult result;

        try
        {
            result = await _store.ShareAsync(entry, userName, cancellationToken);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            AnnounceSharing(exception.Message, InfoBarSeverity.Error);

            return false;
        }

        (string message, InfoBarSeverity severity) = result.Outcome switch
        {
            ShareOutcome.Shared => (Messages.SharedWith(list, entry.Sharing.Members), InfoBarSeverity.Success),
            ShareOutcome.AlreadyShared => (Messages.AlreadyShared(list, userName), InfoBarSeverity.Info),
            ShareOutcome.UnknownUser => (Messages.ShareUnknown(userName), InfoBarSeverity.Error),
            ShareOutcome.Self => (Strings.ShareSelf, InfoBarSeverity.Error),
            _ => (Strings.ShareNotOwner, InfoBarSeverity.Error),
        };

        AnnounceSharing(message, severity);

        return result.Sharing is not null;
    }

    /// <inheritdoc />
    public async Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            if (await _store.StopSharingAsync(entry, cancellationToken))
            {
                return true;
            }

            AnnounceSharing(Messages.NotYours(entry.List.Name), InfoBarSeverity.Error);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            AnnounceSharing(exception.Message, InfoBarSeverity.Error);
        }

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _lists.RefreshAsync(cancellationToken);

            return true;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(Strings.LoadFailedTitle, exception.Message, InfoBarSeverity.Error);

            return false;
        }
    }

    /// <summary>
    /// Says that one file, or one pasted text, was added.
    /// </summary>
    /// <param name="entry">What it became.</param>
    /// <returns>The message.</returns>
    protected virtual string ImportedMessage(WorkspaceEntry entry) => Messages.Imported(entry);

    /// <summary>
    /// Anything a file or the database is allowed to fail with. A bug in this application is not on the
    /// list, and still crashes.
    /// </summary>
    /// <param name="exception">What was thrown.</param>
    /// <returns><see langword="true"/> when it is worth reporting rather than rethrowing.</returns>
    private static bool IsExpected(Exception exception)
        => exception is ListValidationException or IOException or UnauthorizedAccessException
            or NotSupportedException or InvalidOperationException;

    private async Task<WorkspaceEntry?> ImportOneAsync(string path, bool report, CancellationToken cancellationToken)
    {
        try
        {
            WorkspaceEntry entry = await _store.ImportAsync(path, cancellationToken);
            await AdoptAsync(entry, cancellationToken);

            if (report)
            {
                await ReportAsync(Strings.DoneTitle, ImportedMessage(entry), InfoBarSeverity.Success);
            }

            return entry;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(
                Strings.ImportFailedTitle,
                Messages.FileProblem(Path.GetFileName(path), exception.Message),
                InfoBarSeverity.Error);

            return null;
        }
    }

    private async Task<WorkspaceEntry?> StoreAsync(
        Func<Task<WorkspaceEntry>> store,
        bool open,
        CancellationToken cancellationToken)
    {
        try
        {
            WorkspaceEntry entry = await store();
            _lists.Track(entry);

            if (open)
            {
                await _lists.OpenAsync(entry, cancellationToken);
            }

            return entry;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            await ReportAsync(Strings.SaveFailedTitle, exception.Message, InfoBarSeverity.Error);

            return null;
        }
    }

    private async Task AdoptAsync(WorkspaceEntry entry, CancellationToken cancellationToken)
    {
        _lists.Track(entry);
        await _lists.OpenAsync(entry, cancellationToken);
    }

    /// <summary>
    /// Shows what became of a request about sharing, without waiting: the info bar's task ends when the bar
    /// is closed, and the card has to show the change before that.
    /// </summary>
    /// <param name="message">What happened.</param>
    /// <param name="severity">How serious it is.</param>
    private void AnnounceSharing(string message, InfoBarSeverity severity)
        => _ = ReportAsync(Strings.ShareTitle, message, severity);

    /// <summary>
    /// Shows an outcome in the info bar.
    /// </summary>
    /// <param name="title">The bar's title.</param>
    /// <param name="message">What happened.</param>
    /// <param name="severity">How serious it is.</param>
    /// <returns>A task that completes once the bar is shown.</returns>
    protected async Task ReportAsync(string title, string message, InfoBarSeverity severity)
        => await _infoBar.ShowAsync(bar =>
        {
            bar.Title = title;
            bar.Message = message;
            bar.Severity = severity;
        });
}
