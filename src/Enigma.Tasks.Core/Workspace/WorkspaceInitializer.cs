using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Legacy;
using Enigma.Tasks.Core.Storage.Sqlite;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The default <see cref="IWorkspaceInitializer"/>.
/// </summary>
public sealed class WorkspaceInitializer : IWorkspaceInitializer
{
    /// <summary>
    /// What a catalog's file name was prefixed with where it was used as a key, a list and a catalog
    /// being free to have files of the same name.
    /// </summary>
    private const string CatalogKeyPrefix = "catalog:";

    private readonly DataLocation _location;
    private readonly ISettingsService _settings;
    private readonly ILegacyImporter _importer;
    private readonly IListRepository _repository;
    private readonly SqliteDatabase _database;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <remarks>
    /// Five parameters, as this is where start-up comes together: what earlier versions left in files, in the
    /// settings and in the database is brought in line here, once, and nowhere else.
    /// </remarks>
    /// <param name="location">Where earlier versions kept their files.</param>
    /// <param name="settings">Says which folder was chosen instead, and names files.</param>
    /// <param name="importer">Reads the files into the database.</param>
    /// <param name="repository">The lists of this machine's database.</param>
    /// <param name="database">The file they are in; says whether it had to set an earlier version's aside.</param>
    public WorkspaceInitializer(
        DataLocation location,
        ISettingsService settings,
        ILegacyImporter importer,
        IListRepository repository,
        SqliteDatabase database)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(importer);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(database);

        _location = location;
        _settings = settings;
        _importer = importer;
        _repository = repository;
        _database = database;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceProblem>> InitializeAsync(CancellationToken cancellationToken = default)
    {
        string? chosen = _settings.Current.WorkspacePath;
        string folder = string.IsNullOrWhiteSpace(chosen) ? _location.LegacyListsPath : chosen;

        LegacyImportResult lists = await _importer
            .ImportAsync(new LegacyFolder(folder, ListKind.List), cancellationToken)
            .ConfigureAwait(false);

        LegacyImportResult? catalogs = _location.LegacyCatalogsPath is { } catalogFolder
            ? await _importer
                .ImportAsync(new LegacyFolder(catalogFolder, ListKind.Catalog), cancellationToken)
                .ConfigureAwait(false)
            : null;

        List<WorkspaceProblem> problems = [.. lists.Problems, .. catalogs?.Problems ?? []];

        // The imports opened the database, so this is known by now.
        if (_database.SetAsidePath is { } setAside)
        {
            problems.Add(new WorkspaceProblem(
                setAside,
                CoreText.DatabaseSetAside));
        }

        // Not only after an import: if the application stopped between the two, this is where the
        // settings catch up.
        await _settings.UpdateAsync(settings => Follow(settings, lists, catalogs), cancellationToken).ConfigureAwait(false);

        if (lists.IsFinished || folder == _location.LegacyListsPath || Directory.Exists(folder))
        {
            return problems;
        }

        // A chosen folder that is not there: a drive that is not mounted, most likely. Worth saying
        // while it explains an empty application, and not at every start for ever after.
        return (await _repository.GetAllAsync(ListKind.List, cancellationToken).ConfigureAwait(false)).Count > 0
            ? problems
            : [.. problems, new WorkspaceProblem(folder, CoreText.FolderMissing)];
    }

    private static AppSettings Follow(AppSettings settings, LegacyImportResult lists, LegacyImportResult? catalogs)
    {
        AppSettings updated = settings;

        if (updated.LastListFile is { } lastFile)
        {
            if (Find(lists.Imported, lastFile) is { } lastId)
            {
                updated = updated with { LastListId = lastId, LastListFile = null };
            }
            else if (lists.IsFinished)
            {
                updated = updated with { LastListFile = null };
            }
        }

        foreach ((string key, IReadOnlyList<string> folded) in settings.CollapsedCategories)
        {
            string? id = key.StartsWith(CatalogKeyPrefix, StringComparison.Ordinal)
                ? catalogs is null ? null : Find(catalogs.Imported, key[CatalogKeyPrefix.Length..])
                : Find(lists.Imported, key);

            if (id is not null)
            {
                updated = updated.WithCollapsed(key, []).WithCollapsed(id, folded);
            }
        }

        return updated;
    }

    /// <summary>
    /// Finds the list a file became. Settings may spell the name in another case than the folder does.
    /// </summary>
    /// <param name="imported">The imported files.</param>
    /// <param name="file">The file name to look for.</param>
    /// <returns>The list's identity, if the file was imported.</returns>
    private static string? Find(IReadOnlyDictionary<string, string> imported, string file)
        => imported.TryGetValue(file, out string? id)
            ? id
            : imported.FirstOrDefault(pair => string.Equals(pair.Key, file, StringComparison.OrdinalIgnoreCase)).Value;
}
