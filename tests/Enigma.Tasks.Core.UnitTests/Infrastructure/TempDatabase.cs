using System;
using System.IO;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage.Legacy;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// A database file of its own, in a temporary folder that goes away with the test.
/// </summary>
public sealed class TempDatabase : IDisposable
{
    /// <summary>
    /// Initialises a new instance. The file is not created until something opens it.
    /// </summary>
    public TempDatabase()
    {
        Folder = Path.Combine(Path.GetTempPath(), "enigma-tasks-tests", Guid.NewGuid().ToString("N"));
        File = Path.Combine(Folder, "nested", "tasks.db");
        Repository = Reopen();
    }

    /// <summary>
    /// Gets the temporary folder.
    /// </summary>
    public string Folder { get; }

    /// <summary>
    /// Gets the database file.
    /// </summary>
    public string File { get; }

    /// <summary>
    /// Gets a repository over the file.
    /// </summary>
    public SqlListRepository Repository { get; }

    /// <summary>
    /// Builds everything anew over the same file, as the next start of the application does.
    /// </summary>
    /// <returns>A repository that remembers nothing.</returns>
    public SqlListRepository Reopen() => new(new SqliteDatabase(File));

    /// <summary>
    /// Builds a repository over the same file for somebody else, as if it were a shared database.
    /// </summary>
    /// <param name="userName">Who the lists are read and written for.</param>
    /// <returns>Their repository.</returns>
    public SqlListRepository OpenAs(string userName) => new(new SqliteDatabase(File, userName));

    /// <summary>
    /// Builds an importer of earlier versions' files, as the next start of the application does.
    /// </summary>
    /// <returns>The importer.</returns>
    public LegacyFileImporter Importer()
        => new(new SqliteDatabase(File), new ListJsonSerializer(new ListIdGenerator()));

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, recursive: true);
            }
        }
        catch (IOException)
        {
            // A temporary directory that survives a test run is the operating system's problem.
        }
    }
}
