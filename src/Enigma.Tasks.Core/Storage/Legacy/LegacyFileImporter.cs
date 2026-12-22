using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Data.Sqlite;

namespace Enigma.Tasks.Core.Storage.Legacy;

/// <summary>
/// The default <see cref="ILegacyImporter"/>, keeping its record in the database it imports into.
/// </summary>
/// <remarks>
/// <para>
/// A list and the note that its file has been imported are written in one transaction, so a crash at any
/// point leaves a file either imported or not — never imported twice.
/// </para>
/// <para>
/// A folder is finished, and never looked at again, once every file in it was either imported or turned
/// out not to be a list. A file that could not be <em>opened</em> — a permission, a lock, a drive that
/// went away — keeps the folder unfinished, so it is tried again at the next start, and so does a folder
/// that is not there.
/// </para>
/// <para>
/// A folder is recorded by its kind, not its path: an installation has one folder of lists and one of
/// catalogs, wherever they are.
/// </para>
/// </remarks>
public sealed class LegacyFileImporter : ILegacyImporter
{
    /// <summary>
    /// The file name the folder itself is recorded under; no file has it.
    /// </summary>
    private const string WholeFolder = "";

    private readonly SqliteDatabase _database;
    private readonly ListJsonSerializer _json;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="database">The database to import into.</param>
    /// <param name="json">Reads the files.</param>
    public LegacyFileImporter(SqliteDatabase database, ListJsonSerializer json)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(json);

        _database = database;
        _json = json;
    }

    /// <inheritdoc />
    public Task<LegacyImportResult> ImportAsync(LegacyFolder folder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(folder);

        return Task.Run(() => Import(folder, cancellationToken), cancellationToken);
    }

    private LegacyImportResult Import(LegacyFolder folder, CancellationToken cancellationToken)
    {
        string kind = SqliteListRepository.KindName(folder.Kind);
        Dictionary<string, string> imported = _database.Use(connection => ReadRecord(connection, kind));

        if (imported.Remove(WholeFolder))
        {
            return new LegacyImportResult(imported, [], IsFinished: true);
        }

        if (!Directory.Exists(folder.Path))
        {
            return new LegacyImportResult(imported, [], IsFinished: false);
        }

        List<WorkspaceProblem> problems = [];
        bool finished = true;

        try
        {
            foreach (string path in Directory
                .EnumerateFiles(folder.Path, "*" + ListFileName.JsonExtension, SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!imported.ContainsKey(Path.GetFileName(path)))
                {
                    finished &= ImportFile(path, folder.Kind, kind, imported, problems);
                }
            }
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            problems.Add(new WorkspaceProblem(folder.Path, exception.Message));
            finished = false;
        }

        if (finished)
        {
            _database.Use(connection =>
            {
                using SqliteTransaction transaction = connection.BeginTransaction();
                Record(transaction, kind, WholeFolder, string.Empty);
                transaction.Commit();

                return true;
            });
        }

        return new LegacyImportResult(imported, problems, finished);
    }

    private bool ImportFile(
        string path,
        ListKind kind,
        string kindName,
        Dictionary<string, string> imported,
        List<WorkspaceProblem> problems)
    {
        string name = Path.GetFileName(path);

        try
        {
            TaskList list = _json.Deserialize(File.ReadAllText(path));

            if (kind == ListKind.Catalog)
            {
                ListOperations.SetAllDone(list, done: false);
            }

            imported[name] = _database.Use(connection =>
            {
                string id = Guid.CreateVersion7().ToString();

                using SqliteTransaction transaction = connection.BeginTransaction();
                SqliteListRepository.Insert(transaction, id, kind, list);
                Record(transaction, kindName, name, id);
                transaction.Commit();

                return id;
            });

            return true;
        }
        catch (ListValidationException exception)
        {
            // Not a list, and it never will be by itself: said once, and left where it is.
            problems.Add(new WorkspaceProblem(path, exception.Message));

            return true;
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            problems.Add(new WorkspaceProblem(path, exception.Message));

            return false;
        }
    }

    /// <summary>
    /// Tells a file that cannot be opened from a database that failed, which is the caller's business.
    /// </summary>
    /// <param name="exception">What was thrown.</param>
    /// <returns><see langword="true"/> for the file system's own failures.</returns>
    private static bool IsUnavailable(Exception exception)
        => exception is UnauthorizedAccessException or (IOException and not ListStorageException);

    private static void Record(SqliteTransaction transaction, string kind, string file, string listId)
        => SqliteListRepository.Execute(
            transaction,
            "INSERT INTO legacy_imports (kind, file, list_id) VALUES ($kind, $file, $list);",
            ("$kind", kind),
            ("$file", file),
            ("$list", listId));

    private static Dictionary<string, string> ReadRecord(SqliteConnection connection, string kind)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT file, list_id FROM legacy_imports WHERE kind = $kind;";
        command.Parameters.AddWithValue("$kind", kind);
        using SqliteDataReader reader = command.ExecuteReader();

        Dictionary<string, string> record = new(StringComparer.Ordinal);

        while (reader.Read())
        {
            record.Add(reader.GetString(0), reader.GetString(1));
        }

        return record;
    }
}
