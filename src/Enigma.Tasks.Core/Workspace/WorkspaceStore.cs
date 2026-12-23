using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The default <see cref="IWorkspaceStore"/>, over an <see cref="IListRepository"/>.
/// </summary>
/// <remarks>
/// Not sealed so <see cref="CatalogStore"/> can reuse every operation over the other kind of list.
/// </remarks>
public class WorkspaceStore : IWorkspaceStore
{
    /// <summary>
    /// The largest file an import reads. A list of a few hundred items is a few tens of kilobytes; the
    /// bound is there so a video picked by mistake is refused instead of being read into memory whole.
    /// </summary>
    public const int MaxImportBytes = 4 * 1024 * 1024;

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// One write at a time: a rename and a scheduled save of the same list must not both start from the
    /// same version.
    /// </summary>
    private readonly SemaphoreSlim _writes = new(1, 1);

    private readonly IListRepository _repository;
    private readonly ListOperations _operations;
    private readonly ListTextReader _reader;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="repository">Where the lists are kept.</param>
    /// <param name="operations">Creates and copies lists.</param>
    /// <param name="reader">Reads an imported file in whichever format it is in.</param>
    public WorkspaceStore(IListRepository repository, ListOperations operations, ListTextReader reader)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(reader);

        _repository = repository;
        _operations = operations;
        _reader = reader;
    }

    /// <summary>
    /// Gets which kind of list this store holds.
    /// </summary>
    protected virtual ListKind Kind => ListKind.List;

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<StoredList> stored = await _repository
            .GetAllAsync(Kind, cancellationToken)
            .ConfigureAwait(false);

        return [.. stored
            .OrderBy(list => list.List.Name, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(list => list.Id, StringComparer.Ordinal)
            .Select(list => new WorkspaceEntry(list.Id, list.List)
            {
                Version = list.Version,
                Sharing = list.Sharing,
            })];
    }

    /// <inheritdoc />
    public Task<WorkspaceEntry> CreateAsync(string? name = null, CancellationToken cancellationToken = default)
        => AddAsync(_operations.CreateList(name), cancellationToken);

    /// <inheritdoc />
    public async Task<WorkspaceEntry> AddAsync(TaskList list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);

        Admit(list);

        WorkspaceEntry entry = new(Guid.CreateVersion7().ToString(), list);

        await _repository.InsertAsync(entry.Id, Kind, list, cancellationToken).ConfigureAwait(false);

        return entry;
    }

    /// <inheritdoc />
    public async Task SaveAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // Before waiting: the list belongs to the caller's thread, which goes on changing it.
        TaskList list = entry.List.Snapshot();

        await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (entry.IsDeleted)
            {
                return;
            }

            switch (await _repository.UpdateAsync(entry.Id, list, entry.Version, cancellationToken).ConfigureAwait(false))
            {
                case UpdateResult.Saved:
                    entry.Version++;
                    break;

                case UpdateResult.Changed:
                    throw new ListChangedElsewhereException(
                        $"Someone else changed \"{list.Name}\" in the meantime, so your last change was not saved.",
                        isGone: false);

                default:
                    throw new ListChangedElsewhereException(
                        $"\"{list.Name}\" is not there any more: it was deleted, or is no longer shared with you.",
                        isGone: true);
            }
        }
        finally
        {
            _writes.Release();
        }
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry> ImportAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);

        FileStream source = File.OpenRead(sourcePath);

        await using (source.ConfigureAwait(false))
        {
            return await ImportAsync(source, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry> ImportAsync(Stream source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        string text = await ReadBoundedAsync(source, cancellationToken).ConfigureAwait(false);

        return await ImportTextAsync(text, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry> ImportTextAsync(string text, CancellationToken cancellationToken = default)
        => await AddAsync(_reader.Parse(text), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<string> ExportAsync(
        TaskList list,
        string destinationPath,
        ListFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentException.ThrowIfNullOrEmpty(destinationPath);

        await AtomicFile.WriteAsync(destinationPath, Write(list, format), cancellationToken).ConfigureAwait(false);

        return destinationPath;
    }

    /// <inheritdoc />
    public async Task ExportAsync(
        TaskList list,
        Stream destination,
        ListFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(destination);

        await destination.WriteAsync(Utf8NoBom.GetBytes(Write(list, format)), cancellationToken).ConfigureAwait(false);
        await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<WorkspaceEntry> DuplicateAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        TaskList copy = _operations.Clone(entry.List, withNewIds: true);
        copy.Name = entry.List.Name + " (copy)";

        return AddAsync(copy, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> RenameAsync(
        WorkspaceEntry entry,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (ListOperations.RenameList(entry.List, name) is null)
        {
            return false;
        }

        await SaveAsync(entry, cancellationToken).ConfigureAwait(false);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // In turn with the saves: one that starts now would find the list gone and blame somebody else.
        await _writes.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            bool deleted = await _repository.DeleteAsync(entry.Id, cancellationToken).ConfigureAwait(false);
            entry.IsDeleted = true;

            return deleted;
        }
        finally
        {
            _writes.Release();
        }
    }

    /// <inheritdoc />
    public async Task<ShareResult> ShareAsync(
        WorkspaceEntry entry,
        string userName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        ShareResult result = await _repository.ShareAsync(entry.Id, userName, cancellationToken).ConfigureAwait(false);

        if (result.Sharing is { } sharing)
        {
            entry.Sharing = sharing;
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<bool> StopSharingAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (!await _repository.StopSharingAsync(entry.Id, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        entry.Sharing = entry.Sharing with { Members = [] };

        return true;
    }

    /// <summary>
    /// Prepares a list on its way in — created, added, imported or duplicated — before it is first
    /// stored. The lists keep one exactly as it comes.
    /// </summary>
    /// <param name="list">The incoming list, changed in place.</param>
    protected virtual void Admit(TaskList list)
    {
    }

    private static string Write(TaskList list, ListFormat format)
        => format == ListFormat.Markdown ? MarkdownListSerializer.Write(list) : ListJsonSerializer.Serialize(list);

    /// <summary>
    /// Reads a stream as text, refusing it once it passes <see cref="MaxImportBytes"/>.
    /// </summary>
    /// <param name="source">The stream to read.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The text, a UTF-8 byte-order mark dropped if there was one.</returns>
    /// <exception cref="ListValidationException">The stream is larger than the bound.</exception>
    private static async Task<string> ReadBoundedAsync(Stream source, CancellationToken cancellationToken)
    {
        using MemoryStream buffer = new();
        byte[] chunk = new byte[81920];
        int read;

        while ((read = await source.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > MaxImportBytes)
            {
                throw new ListValidationException(new ListValidationError(
                    "file-too-large",
                    string.Empty,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"This file is too large to be a list (more than {MaxImportBytes / (1024 * 1024)} MB).")));
            }

            buffer.Write(chunk, 0, read);
        }

        buffer.Position = 0;

        using StreamReader reader = new(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }
}
