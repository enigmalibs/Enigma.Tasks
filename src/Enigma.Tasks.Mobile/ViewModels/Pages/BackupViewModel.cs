using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// The Settings page's two backup commands: every list and catalog to one file, and such files to the
/// database in use.
/// </summary>
/// <remarks>
/// The database must not be changed while one of them runs: an import adds the lists one by one to whichever
/// is in use. The page disables the switch meanwhile.
/// </remarks>
public sealed class BackupViewModel : ObservableObject
{
    private readonly IBackupService _backup;
    private readonly IFilePicker _picker;
    private readonly IDatabaseSwitcher _switcher;
    private readonly INotificationService _notifications;
    private readonly ILogger<BackupViewModel> _logger;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="backup">Writes and reads the file.</param>
    /// <param name="picker">Asks which file.</param>
    /// <param name="switcher">Saves what is pending, and reads the lists again.</param>
    /// <param name="notifications">Where an outcome is reported.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public BackupViewModel(
        IBackupService backup,
        IFilePicker picker,
        IDatabaseSwitcher switcher,
        INotificationService notifications,
        ILogger<BackupViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(logger);

        _backup = backup;
        _logger = logger;
        _picker = picker;
        _switcher = switcher;
        _notifications = notifications;

        ExportCommand = new AsyncRelayCommand(OnExportAsync, () => !IsBusy);
        ImportCommand = new AsyncRelayCommand(OnImportAsync, () => !IsBusy);
    }

    /// <summary>
    /// Gets a value indicating whether one of the two commands runs.
    /// </summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                ExportCommand.NotifyCanExecuteChanged();
                ImportCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets the command that writes every list and catalog to a file.</summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>Gets the command that adds every list and catalog of one or more files.</summary>
    public AsyncRelayCommand ImportCommand { get; }

    private async Task OnExportAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;

        try
        {
            using IPickedFile? file = await _picker.PickSaveTargetAsync(BackupFile.SuggestedName, cancellationToken);

            if (file is null)
            {
                return;
            }

            // The file must hold the last tick.
            await _switcher.FlushAsync(cancellationToken);

            // Opening the file empties it, and it may be the previous backup: first make sure that there is
            // something to put in it.
            using MemoryStream content = new();
            BackupSummary written = await _backup.ExportAsync(content, cancellationToken);
            content.Position = 0;

            await using (Stream destination = await file.OpenWriteAsync())
            {
                await content.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }

            _notifications.Show(Strings.BackupExported(written.Lists, written.Catalogs));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            _logger.LogFailure(exception, "Writing a backup");
            _notifications.Show(Format(Strings.BackupExportFailed, exception.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnImportAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        IReadOnlyList<IPickedFile> files = [];

        try
        {
            files = await _picker.PickFilesToOpenAsync(cancellationToken);

            if (files.Count > 0)
            {
                await ImportAsync(files, cancellationToken);
            }
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            _logger.LogFailure(exception, "Choosing a backup");
            _notifications.Show(exception.Message);
        }
        finally
        {
            foreach (IPickedFile file in files)
            {
                file.Dispose();
            }

            IsBusy = false;
        }
    }

    private async Task ImportAsync(IReadOnlyList<IPickedFile> files, CancellationToken cancellationToken)
    {
        BackupSummary added = new(0, 0);
        string? refused = null;
        bool databaseFailed = false;

        foreach (IPickedFile file in files)
        {
            try
            {
                await using Stream source = await file.OpenReadAsync();
                BackupSummary summary = await _backup.ImportAsync(source, cancellationToken);
                added = new BackupSummary(added.Lists + summary.Lists, added.Catalogs + summary.Catalogs);
            }
            catch (Exception exception) when (exception is ListValidationException || IsExpected(exception))
            {
                _logger.LogFailure(exception, "Reading a backup");
                refused = Format(Strings.BackupRefused, file.Name, exception.Message);
                databaseFailed = exception is ListStorageException;

                break;
            }
        }

        bool anyAdded = added.Lists + added.Catalogs > 0;
        string? unread = null;

        // Only the database can fail part-way through a file: what did arrive has to show.
        if (refused is null || anyAdded || databaseFailed)
        {
            unread = await _switcher.ReloadAsync(cancellationToken);
        }

        // One report: a notification takes the place of the one before.
        string?[] sentences =
        [
            refused is null || anyAdded ? Strings.BackupImported(added.Lists, added.Catalogs) : null,
            refused,
            databaseFailed ? null : unread,
        ];
        _notifications.Show(string.Join(Environment.NewLine, sentences.Where(sentence => sentence is not null)));
    }

    private static bool IsExpected(Exception exception)
        => exception is IOException or UnauthorizedAccessException;

    private static string Format(string format, params object[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
