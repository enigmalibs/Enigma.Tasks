using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The default <see cref="IWorkspaceStore"/>: a folder of <c>.json</c> list files.
/// </summary>
public sealed class WorkspaceStore : IWorkspaceStore
{
    private readonly ISettingsService _settings;
    private readonly ListOperations _operations;
    private readonly ListJsonSerializer _json;
    private readonly ListTextReader _reader;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which folder the lists live in.</param>
    /// <param name="operations">Creates and copies lists.</param>
    /// <param name="json">Reads and writes the list format.</param>
    /// <param name="reader">Reads an imported file in whichever format it is in.</param>
    public WorkspaceStore(
        ISettingsService settings,
        ListOperations operations,
        ListJsonSerializer json,
        ListTextReader reader)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(reader);

        _settings = settings;
        _operations = operations;
        _json = json;
        _reader = reader;
    }

    /// <inheritdoc />
    public string RootPath => _settings.Current.WorkspacePath;

    /// <inheritdoc />
    public async Task<WorkspaceLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        string root = EnsureRoot();

        List<WorkspaceEntry> entries = [];
        List<WorkspaceProblem> problems = [];

        foreach (string path in Directory
            .EnumerateFiles(root, "*" + ListFileName.JsonExtension, SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                string text = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
                entries.Add(new WorkspaceEntry(path, _json.Deserialize(text)));
            }
            catch (Exception exception) when (exception is ListValidationException or IOException or UnauthorizedAccessException)
            {
                // Left exactly where it is: it is the user's file, and the next save must not
                // land on top of something this application merely failed to understand.
                problems.Add(new WorkspaceProblem(path, exception.Message));
            }
        }

        return new WorkspaceLoadResult(
            [.. entries.OrderBy(entry => entry.List.Name, StringComparer.InvariantCultureIgnoreCase)
                .ThenBy(entry => entry.FileName, StringComparer.OrdinalIgnoreCase)],
            problems);
    }

    /// <inheritdoc />
    public async Task<WorkspaceEntry> CreateAsync(string? name = null, CancellationToken cancellationToken = default)
    {
        TaskList list = _operations.CreateList(name);

        return await AddAsync(list, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        EnsureRoot();

        await AtomicFile.WriteAsync(entry.Path, ListJsonSerializer.Serialize(entry.List), cancellationToken)
            .ConfigureAwait(false);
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
    public async Task<WorkspaceEntry> DuplicateAsync(
        WorkspaceEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        TaskList copy = _operations.Clone(entry.List, withNewIds: true);
        copy.Name = entry.List.Name + " (copie)";

        return await AddAsync(copy, cancellationToken).ConfigureAwait(false);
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

        string root = EnsureRoot();
        string wanted = ListFileName.Unique(root, entry.List.Name, ListFileName.JsonExtension, entry.Path);

        await AtomicFile.WriteAsync(wanted, ListJsonSerializer.Serialize(entry.List), cancellationToken)
            .ConfigureAwait(false);

        // The new file is in place before the old one goes, so a failure in between leaves two
        // readable lists rather than none.
        if (!PathsMatch(wanted, entry.Path) && File.Exists(entry.Path))
        {
            File.Delete(entry.Path);
        }

        entry.Path = wanted;

        return true;
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(WorkspaceEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(entry.Path))
        {
            return Task.FromResult(false);
        }

        File.Delete(entry.Path);

        return Task.FromResult(true);
    }

    private async Task<WorkspaceEntry> AddAsync(TaskList list, CancellationToken cancellationToken)
    {
        string root = EnsureRoot();
        WorkspaceEntry entry = new(ListFileName.Unique(root, list.Name), list);

        await SaveAsync(entry, cancellationToken).ConfigureAwait(false);

        return entry;
    }

    private string EnsureRoot()
    {
        string root = RootPath;

        if (string.IsNullOrWhiteSpace(root))
        {
            throw new InvalidOperationException("Aucun dossier de listes n’est configuré.");
        }

        Directory.CreateDirectory(root);

        return root;
    }

    private static bool PathsMatch(string left, string right)
        => string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
}
