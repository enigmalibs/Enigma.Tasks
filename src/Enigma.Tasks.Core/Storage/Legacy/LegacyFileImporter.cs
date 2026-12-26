using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;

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

        return Task.Run(() => RunAsync(folder, cancellationToken), cancellationToken);
    }

    private async Task<LegacyImportResult> RunAsync(LegacyFolder folder, CancellationToken cancellationToken)
    {
        string kind = SqlListRepository.KindName(folder.Kind);
        Dictionary<string, string> imported = await _database
            .UseAsync((connection, token) => ReadRecordAsync(connection, kind, token), cancellationToken)
            .ConfigureAwait(false);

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
                    finished &= await ImportFileAsync(path, folder.Kind, kind, imported, problems, cancellationToken)
                        .ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            problems.Add(new WorkspaceProblem(folder.Path, exception.Explanation));
            finished = false;
        }

        if (finished)
        {
            await _database.UseAsync(
                async (connection, token) =>
                {
                    DbTransaction transaction = await connection.BeginTransactionAsync(token).ConfigureAwait(false);

                    await using (transaction.ConfigureAwait(false))
                    {
                        await RecordAsync(connection, transaction, kind, WholeFolder, string.Empty, token).ConfigureAwait(false);
                        await transaction.CommitAsync(token).ConfigureAwait(false);
                    }

                    return true;
                },
                cancellationToken).ConfigureAwait(false);
        }

        return new LegacyImportResult(imported, problems, finished);
    }

    private async Task<bool> ImportFileAsync(
        string path,
        ListKind kind,
        string kindName,
        Dictionary<string, string> imported,
        List<WorkspaceProblem> problems,
        CancellationToken cancellationToken)
    {
        string name = Path.GetFileName(path);

        try
        {
            TaskList list = _json.Deserialize(File.ReadAllText(path));

            if (kind == ListKind.Catalog)
            {
                ListOperations.SetAllDone(list, done: false);
            }

            imported[name] = await _database.UseAsync(
                async (connection, token) =>
                {
                    string id = Guid.CreateVersion7().ToString();

                    DbTransaction transaction = await connection.BeginTransactionAsync(token).ConfigureAwait(false);

                    await using (transaction.ConfigureAwait(false))
                    {
                        string owner = await SqlListRepository
                            .EnsureUserAsync(connection, transaction, _database.UserName, token)
                            .ConfigureAwait(false);
                        await SqlListRepository
                            .InsertAsync(connection, transaction, id, kind, owner, list, token)
                            .ConfigureAwait(false);
                        await RecordAsync(connection, transaction, kindName, name, id, token).ConfigureAwait(false);
                        await transaction.CommitAsync(token).ConfigureAwait(false);
                    }

                    return id;
                },
                cancellationToken).ConfigureAwait(false);

            return true;
        }
        catch (ListValidationException exception)
        {
            // Not a list, and it never will be by itself: said once, and left where it is.
            problems.Add(new WorkspaceProblem(path, exception.Explanation));

            return true;
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            problems.Add(new WorkspaceProblem(path, exception.Explanation));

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

    private static Task<int> RecordAsync(
        DbConnection connection,
        DbTransaction transaction,
        string kind,
        string file,
        string listId,
        CancellationToken cancellationToken)
        => SqlListRepository.ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO legacy_imports (kind, file, list_id) VALUES (@kind, @file, @list);",
            cancellationToken,
            ("@kind", kind),
            ("@file", file),
            ("@list", listId));

    private static async Task<Dictionary<string, string>> ReadRecordAsync(
        DbConnection connection,
        string kind,
        CancellationToken cancellationToken)
    {
        Dictionary<string, string> record = new(StringComparer.Ordinal);
        DbCommand command = connection.CreateCommand();

        await using (command.ConfigureAwait(false))
        {
            command.CommandText = "SELECT file, list_id FROM legacy_imports WHERE kind = @kind;";

            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = "@kind";
            parameter.Value = kind;
            command.Parameters.Add(parameter);

            DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            await using (reader.ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    record.Add(reader.GetString(0), reader.GetString(1));
                }
            }
        }

        return record;
    }
}
