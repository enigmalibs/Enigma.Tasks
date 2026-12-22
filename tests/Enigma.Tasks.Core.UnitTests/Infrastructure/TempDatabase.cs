using System;
using System.IO;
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
    public SqliteListRepository Repository { get; }

    /// <summary>
    /// Builds everything anew over the same file, as the next start of the application does.
    /// </summary>
    /// <returns>A repository that remembers nothing.</returns>
    public SqliteListRepository Reopen() => new(new SqliteDatabase(File));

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
