using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The Database card's two commands: every list and catalog to one file, and such a file to the database in
/// use.
/// </summary>
/// <remarks>
/// The database must not be changed while one of them runs: an import adds the lists one by one to whichever
/// is in use. The page disables the rest of the card meanwhile.
/// </remarks>
public sealed class BackupViewModel : ViewModelBase
{
    private readonly IBackupService _backup;
    private readonly IFilePicker _picker;
    private readonly IDatabaseSwitcher _switcher;
    private readonly IInfoBarService _infoBar;
    private readonly ILogger<BackupViewModel> _logger;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="backup">Writes and reads the file.</param>
    /// <param name="picker">Asks which file.</param>
    /// <param name="switcher">Saves what is pending, and reads the lists again.</param>
    /// <param name="infoBar">Where an outcome is reported.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public BackupViewModel(
        IBackupService backup,
        IFilePicker picker,
        IDatabaseSwitcher switcher,
        IInfoBarService infoBar,
        ILogger<BackupViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(infoBar);
        ArgumentNullException.ThrowIfNull(logger);

        _backup = backup;
        _logger = logger;
        _picker = picker;
        _switcher = switcher;
        _infoBar = infoBar;

        ExportCommand = new AsyncRelayCommand(OnExportAsync, () => IsNotBusy);
        ImportCommand = new AsyncRelayCommand(OnImportAsync, () => IsNotBusy);
    }

    /// <summary>Gets the command that writes every list and catalog to a file.</summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>Gets the command that adds every list and catalog of a file.</summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        ExportCommand.NotifyCanExecuteChanged();
        ImportCommand.NotifyCanExecuteChanged();
    }

    private Task OnExportAsync(CancellationToken cancellationToken)
        => RunAsync(async () =>
        {
            if (await _picker.PickBackupDestinationAsync(cancellationToken) is not { } path)
            {
                return;
            }

            // The file must hold the last tick, including one made while the dialog was open.
            await _switcher.FlushAsync(cancellationToken);
            BackupSummary written = await _backup.ExportAsync(path, cancellationToken);

            Report(
                Messages.BackupExported(written.Lists, written.Catalogs, Path.GetFileName(path)),
                InfoBarSeverity.Success);
        });

    private Task OnImportAsync(CancellationToken cancellationToken)
        => RunAsync(async () =>
        {
            if (await _picker.PickBackupToOpenAsync(cancellationToken) is not { } path)
            {
                return;
            }

            BackupSummary added;

            try
            {
                added = await _backup.ImportAsync(path, cancellationToken);
            }
            catch (ListStorageException)
            {
                // Only the database can fail part-way: what did arrive has to show.
                await _switcher.ReloadAsync(cancellationToken);

                throw;
            }

            string message = Messages.BackupImported(added.Lists, added.Catalogs);
            string? unread = await _switcher.ReloadAsync(cancellationToken);

            Report(
                unread is null ? message : message + " " + unread,
                unread is null ? InfoBarSeverity.Success : InfoBarSeverity.Error);
        });

    /// <summary>
    /// Runs one of the two commands, and reports what stops it.
    /// </summary>
    private async Task RunAsync(Func<Task> work)
    {
        IsBusy = true;

        try
        {
            await work();
        }
        catch (Exception exception) when (exception is ListValidationException or IOException or UnauthorizedAccessException)
        {
            _logger.LogFailure(exception, "Writing or reading a backup");
            Report(exception.Message, InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Shows an outcome in the info bar, without waiting for the user to close it: the commands would stay
    /// busy until then.
    /// </summary>
    private void Report(string message, InfoBarSeverity severity)
        => _infoBar.Announce(Strings.BackupTitle, message, severity);
}
