using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Backup;

/// <summary>
/// Default <see cref="IBackupService"/>, over the two stores of the database in use.
/// </summary>
public sealed class BackupService : IBackupService
{
    private readonly IWorkspaceStore _lists;
    private readonly ICatalogStore _catalogs;
    private readonly ListJsonSerializer _json;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists.</param>
    /// <param name="catalogs">The catalogs.</param>
    /// <param name="json">Reads each list of a backup.</param>
    public BackupService(IWorkspaceStore lists, ICatalogStore catalogs, ListJsonSerializer json)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(json);

        _lists = lists;
        _catalogs = catalogs;
        _json = json;
    }

    /// <inheritdoc />
    public async Task<BackupSummary> ExportAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(destinationPath);

        BackupContent content = await LoadAsync(cancellationToken).ConfigureAwait(false);
        await AtomicFile.WriteAsync(destinationPath, BackupFile.Write(content), cancellationToken).ConfigureAwait(false);

        return Count(content);
    }

    /// <inheritdoc />
    public async Task<BackupSummary> ExportAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);

        BackupContent content = await LoadAsync(cancellationToken).ConfigureAwait(false);
        byte[] bytes = Encoding.UTF8.GetBytes(BackupFile.Write(content));
        await destination.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        await destination.FlushAsync(cancellationToken).ConfigureAwait(false);

        return Count(content);
    }

    /// <inheritdoc />
    public async Task<BackupSummary> ImportAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);

        FileStream source = File.OpenRead(sourcePath);

        await using (source.ConfigureAwait(false))
        {
            return await ImportAsync(source, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task<BackupSummary> ImportAsync(Stream source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        string? text = await BoundedText.ReadAsync(source, BackupFile.MaxBytes, cancellationToken).ConfigureAwait(false);

        if (text is null)
        {
            throw new ListValidationException(new ListValidationError(
                "backup-too-large",
                string.Empty,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"This file is too large to be a backup (more than {BackupFile.MaxBytes / (1024 * 1024)} MB).")));
        }

        // The whole file is understood before anything is added.
        BackupContent content = BackupFile.Read(text, _json);

        await AddAsync(_lists, content.Lists, cancellationToken).ConfigureAwait(false);
        await AddAsync(_catalogs, content.Catalogs, cancellationToken).ConfigureAwait(false);

        return Count(content);
    }

    private static async Task AddAsync(IWorkspaceStore store, IReadOnlyList<TaskList> lists, CancellationToken cancellationToken)
    {
        foreach (TaskList list in lists)
        {
            await store.AddAsync(list, cancellationToken).ConfigureAwait(false);
        }
    }

    private static BackupSummary Count(BackupContent content) => new(content.Lists.Count, content.Catalogs.Count);

    private async Task<BackupContent> LoadAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<WorkspaceEntry> lists = await _lists.LoadAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<WorkspaceEntry> catalogs = await _catalogs.LoadAsync(cancellationToken).ConfigureAwait(false);

        return new BackupContent([.. lists.Select(entry => entry.List)], [.. catalogs.Select(entry => entry.List)]);
    }
}
