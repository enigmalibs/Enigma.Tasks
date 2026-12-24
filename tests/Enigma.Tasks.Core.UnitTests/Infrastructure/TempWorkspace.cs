using System;
using System.IO;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Legacy;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// A whole installation — settings file, database and the services over them — inside a
/// temporary directory that goes away with the test.
/// </summary>
public sealed class TempWorkspace : IDisposable
{
    private readonly string _installation;

    /// <summary>
    /// Initialises a new instance and creates the folders.
    /// </summary>
    public TempWorkspace()
    {
        _installation = Path.Combine(
            Path.GetTempPath(),
            "enigma-tasks-tests",
            Guid.NewGuid().ToString("N"));

        Root = Path.Combine(_installation, "lists");
        Directory.CreateDirectory(Root);
        CatalogRoot = Path.Combine(_installation, "catalogs");

        Ids = new SequentialIdGenerator();
        Operations = new ListOperations(Ids);
        Json = new ListJsonSerializer(Ids);

        Location = new DataLocation(
            Path.Combine(_installation, "settings.json"),
            Path.Combine(_installation, "tasks.db"),
            Root)
        {
            LegacyCatalogsPath = CatalogRoot,
        };

        Settings = new SettingsService(Location);
        Store = OpenStore();
        CatalogStore = OpenCatalogStore();
    }

    /// <summary>
    /// Gets the folder an earlier version kept its list files in.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// Gets the folder an earlier version kept its catalog files in; not created.
    /// </summary>
    public string CatalogRoot { get; }

    /// <summary>
    /// Gets the store over the catalogs of the same database.
    /// </summary>
    public ICatalogStore CatalogStore { get; }

    /// <summary>
    /// Gets the folder the whole installation lives in.
    /// </summary>
    public string Installation => _installation;

    /// <summary>
    /// Gets where everything is.
    /// </summary>
    public DataLocation Location { get; }

    /// <summary>
    /// Gets the identifier generator the services share.
    /// </summary>
    public SequentialIdGenerator Ids { get; }

    /// <summary>
    /// Gets the model operations.
    /// </summary>
    public ListOperations Operations { get; }

    /// <summary>
    /// Gets the JSON serializer.
    /// </summary>
    public ListJsonSerializer Json { get; }

    /// <summary>
    /// Gets the settings service, pointed at the temporary installation.
    /// </summary>
    public ISettingsService Settings { get; }

    /// <summary>
    /// Gets the store over the temporary database.
    /// </summary>
    public IWorkspaceStore Store { get; }

    /// <summary>
    /// Builds a store over the same database, as the next start of the application does.
    /// </summary>
    /// <returns>A store that remembers nothing.</returns>
    public IWorkspaceStore OpenStore()
        => new WorkspaceStore(
            new SqlListRepository(new SqliteDatabase(Location.DatabasePath)),
            Operations,
            new ListTextReader(Json, new MarkdownListSerializer(Operations)));

    /// <summary>
    /// Builds a catalog store over the same database, as the next start of the application does.
    /// </summary>
    /// <returns>A store that remembers nothing.</returns>
    public ICatalogStore OpenCatalogStore()
        => new CatalogStore(
            new SqlListRepository(new SqliteDatabase(Location.DatabasePath)),
            Operations,
            new ListTextReader(Json, new MarkdownListSerializer(Operations)));

    /// <summary>
    /// Builds what gets the database ready, as the next start of the application does.
    /// </summary>
    /// <param name="settings">The settings of that start.</param>
    /// <returns>The initializer.</returns>
    public IWorkspaceInitializer Initializer(ISettingsService settings)
    {
        SqliteDatabase database = new(Location.DatabasePath);

        return new WorkspaceInitializer(
            Location,
            settings,
            new LegacyFileImporter(database, Json),
            new SqlListRepository(database),
            database);
    }

    /// <summary>
    /// Writes a file into the folder of an earlier version.
    /// </summary>
    /// <param name="fileName">The file's name.</param>
    /// <param name="content">Its content.</param>
    /// <returns>The full path.</returns>
    public string WriteRaw(string fileName, string content)
    {
        string path = Path.Combine(Root, fileName);
        File.WriteAllText(path, content);

        return path;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_installation))
            {
                Directory.Delete(_installation, recursive: true);
            }
        }
        catch (IOException)
        {
            // A temporary directory that survives a test run is the operating system's problem,
            // not a test failure.
        }
    }
}
