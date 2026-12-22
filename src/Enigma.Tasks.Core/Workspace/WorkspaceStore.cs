using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
public sealed class WorkspaceStore : IWorkspaceStore
{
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

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<StoredList> stored = await _repository
            .GetAllAsync(ListKind.List, cancellationToken)
            .ConfigureAwait(false);

        return [.. stored
            .OrderBy(list => list.List.Name, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(list => list.Id, StringComparer.Ordinal)
            .Select(list => new WorkspaceEntry(list.Id, list.List))];
    }

    /// <inheritdoc />
    public Task<WorkspaceEntry> CreateAsync(string? name = null, CancellationToken cancellationToken = default)
        => AddAsync(_operations.CreateList(name), cancellationToken);

    /// <inheritdoc />
    public Task SaveAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return _repository.UpdateAsync(entry.Id, entry.List, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry> ImportAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);

        string text = await File.ReadAllTextAsync(sourcePath, cancellationToken).ConfigureAwait(false);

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

        string content = format == ListFormat.Markdown
            ? MarkdownListSerializer.Write(list)
            : ListJsonSerializer.Serialize(list);

        await AtomicFile.WriteAsync(destinationPath, content, cancellationToken).ConfigureAwait(false);

        return destinationPath;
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
    public Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return _repository.DeleteAsync(entry.Id, cancellationToken);
    }

    private async Task<WorkspaceEntry> AddAsync(TaskList list, CancellationToken cancellationToken)
    {
        WorkspaceEntry entry = new(Guid.CreateVersion7().ToString(), list);

        await _repository.InsertAsync(entry.Id, ListKind.List, list, cancellationToken).ConfigureAwait(false);

        return entry;
    }
}
