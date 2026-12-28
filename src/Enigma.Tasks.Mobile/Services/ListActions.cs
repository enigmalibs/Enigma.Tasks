using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IListActions"/>, over the workspace store.
/// </summary>
/// <remarks>
/// Not sealed so <see cref="CatalogActions"/> can run the very same actions over the catalogs, with
/// its own wording.
/// </remarks>
public class ListActions : IListActions
{
    private readonly IWorkspaceStore _store;
    private readonly IActiveListService _lists;
    private readonly INotificationService _notifications;
    private readonly IFilePicker _picker;
    private readonly ServerStatus _status;
    private readonly ILogger<ListActions> _logger;
    private readonly Func<ListActionWording> _wording;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored lists.</param>
    /// <param name="lists">What the application knows about them.</param>
    /// <param name="notifications">Where outcomes are reported.</param>
    /// <param name="picker">The system picker an export or an import goes through.</param>
    /// <param name="status">Says whether the lists came from the server.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public ListActions(
        IWorkspaceStore store,
        IActiveListService lists,
        INotificationService notifications,
        IFilePicker picker,
        ServerStatus status,
        ILogger<ListActions> logger)
        : this(store, lists, notifications, picker, status, logger, () => ListActionWording.Lists)
    {
    }

    /// <summary>
    /// Initialises a new instance that reports with the given wording.
    /// </summary>
    /// <param name="store">The stored lists.</param>
    /// <param name="lists">What the application knows about them.</param>
    /// <param name="notifications">Where outcomes are reported.</param>
    /// <param name="picker">The system picker an export or an import goes through.</param>
    /// <param name="status">Says whether the lists came from the server.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    /// <param name="wording">Gets the messages that name what the files are, in the current language.</param>
    protected ListActions(
        IWorkspaceStore store,
        IActiveListService lists,
        INotificationService notifications,
        IFilePicker picker,
        ServerStatus status,
        ILogger<ListActions> logger,
        Func<ListActionWording> wording)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(wording);

        _store = store;
        _lists = lists;
        _notifications = notifications;
        _picker = picker;
        _status = status;
        _logger = logger;
        _wording = wording;
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> CreateAsync(string? name, CancellationToken cancellationToken = default)
    {
        try
        {
            WorkspaceEntry entry = await _store.CreateAsync(name, cancellationToken);
            _lists.Track(entry);

            return entry;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Creating a list", _wording().CreateFailed, exception);

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> AddAsync(TaskList list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        try
        {
            WorkspaceEntry entry = await _store.AddAsync(list, cancellationToken);
            _lists.Track(entry);

            return entry;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Adding a list", _wording().CreateFailed, exception);

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry?> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            WorkspaceEntry copy = await _store.DuplicateAsync(entry, cancellationToken);
            _lists.Track(copy);
            Report(Strings.ListDuplicated, copy.List.Name);

            return copy;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Duplicating a list", _wording().DuplicateFailed, exception);

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> RenameAsync(WorkspaceEntry entry, string name, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            // Anything still waiting is written first, so the rename is the last write.
            await _lists.FlushAsync(cancellationToken);

            if (!await _store.RenameAsync(entry, name, cancellationToken))
            {
                return false;
            }

            _lists.Resort();

            return true;
        }
        catch (ListChangedElsewhereException exception)
        {
            _notifications.Show(await _lists.ReloadAfterAsync(exception, _logger, cancellationToken));

            return false;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Renaming a list", _wording().RenameFailed, exception);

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
            // A save still waiting for this list has nothing left to write once it is gone.
            await _lists.FlushAsync(cancellationToken);
            await _store.DeleteAsync(entry, cancellationToken);
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Deleting a list");

            if (isLeaving)
            {
                Report(Strings.LeaveFailed, name, exception.Explanation);
            }
            else
            {
                Report(_wording().DeleteFailed, exception.Explanation);
            }

            return false;
        }

        _lists.Forget(entry);
        Report(isLeaving ? Strings.ListLeft : Strings.ListDeleted, name);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ExportAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            using IPickedFile? file = await _picker.PickSaveTargetAsync(
                ListFileName.Suggest(entry.List.Name),
                cancellationToken);

            if (file is null)
            {
                return false;
            }

            await using (Stream destination = await file.OpenWriteAsync())
            {
                await _store.ExportAsync(entry.List, destination, ListFormat.Json, cancellationToken);
            }

            Report(Strings.Exported, entry.List.Name, file.Name);

            return true;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Exporting a list", _wording().ExportFailed, exception);

            return false;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceEntry>> ImportAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<IPickedFile> files;

        try
        {
            files = await _picker.PickFilesToOpenAsync(cancellationToken);
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Choosing files", Strings.PickFailed, exception);

            return [];
        }

        List<WorkspaceEntry> imported = [];
        List<(string File, string Reason)> refused = [];

        foreach (IPickedFile file in files)
        {
            using (file)
            {
                try
                {
                    await using Stream source = await file.OpenReadAsync();
                    WorkspaceEntry entry = await _store.ImportAsync(source, cancellationToken);

                    _lists.Track(entry);
                    imported.Add(entry);
                }
                catch (Exception exception) when (exception.IsExpected)
                {
                    _logger.LogFailure(exception, "Importing a file");
                    refused.Add((file.Name, exception.Explanation));
                }
            }
        }

        ReportImport(imported, refused);

        return imported;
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
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Sharing a list");
            _notifications.Show(exception.Explanation);

            return false;
        }

        _notifications.Show(result.Outcome switch
        {
            ShareOutcome.Shared => Format(Strings.SharedWith, list, string.Join(", ", entry.Sharing.Members)),
            ShareOutcome.AlreadyShared => Format(Strings.AlreadyShared, list, userName),
            ShareOutcome.UnknownUser => Format(Strings.ShareUnknown, userName),
            ShareOutcome.Self => Strings.ShareSelf,
            _ => Strings.ShareNotOwner,
        });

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

            Report(Strings.NotYours, entry.List.Name);
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Stopping the sharing of a list");
            _notifications.Show(exception.Explanation);
        }

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _lists.RefreshAsync(cancellationToken);

            if (_status.Reason is not { } reason)
            {
                return true;
            }

            Report(Strings.StillOffline, reason);
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            Fail("Reading the lists again", Strings.LoadFailed, exception);
        }

        return false;
    }

    /// <summary>
    /// Says, in one message, what came in and what did not.
    /// </summary>
    private void ReportImport(List<WorkspaceEntry> imported, List<(string File, string Reason)> refused)
    {
        List<string> lines = [];

        if (imported.Count == 1)
        {
            lines.Add(Format(_wording().ImportedOne, imported[0].List.Name));
        }
        else if (imported.Count > 1)
        {
            lines.Add(_wording().ImportedMany(imported.Count));
        }

        if (refused.Count == 1)
        {
            lines.Add(Format(Strings.ImportRefused, refused[0].File, refused[0].Reason));
        }
        else if (refused.Count > 1)
        {
            lines.Add(Strings.ImportRefusedMany(refused.Count));
        }

        if (lines.Count > 0)
        {
            _notifications.Show(string.Join(Environment.NewLine, lines));
        }
    }

    /// <summary>
    /// Logs what stopped an action, and says it.
    /// </summary>
    /// <param name="operation">What was being done, for the log.</param>
    /// <param name="format">The message, which takes the reason.</param>
    /// <param name="exception">What was thrown.</param>
    private void Fail(string operation, string format, Exception exception)
    {
        _logger.LogFailure(exception, operation);
        Report(format, exception.Explanation);
    }

    private void Report(string format, params string[] arguments)
        => _notifications.Show(Format(format, arguments));

    private static string Format(string format, params string[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
