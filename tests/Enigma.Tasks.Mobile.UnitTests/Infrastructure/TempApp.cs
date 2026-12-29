using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// The application's real container, with its data folder moved into a temporary directory that goes
/// away with the test.
/// </summary>
/// <remarks>
/// Everything is the production registration except <see cref="DataLocation"/> and the remote
/// repository, registered again last so they win: a test must never read or write the developer's own
/// lists, nor open a network connection.
/// </remarks>
public sealed class TempApp : IDisposable
{
    private readonly string _installation;
    private readonly string _serverPath;
    private readonly ServiceProvider _provider;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="configure">Replaces registrations — a test double — after the production ones.</param>
    /// <param name="name">Whose lists are read from the remote database.</param>
    /// <param name="serverPath">What stands in for the remote database; a file of its own by default.</param>
    public TempApp(Action<IServiceCollection>? configure = null, string name = "Jo", string? serverPath = null)
    {
        _installation = Path.Combine(Path.GetTempPath(), "enigma-tasks-mobile-tests", Guid.NewGuid().ToString("N"));
        Root = Path.Combine(_installation, "lists");
        Directory.CreateDirectory(Root);
        CatalogRoot = Path.Combine(_installation, "catalogs");

        ServiceCollection services = new();
        App.ConfigureServices(services);
        services.AddSingleton(new DataLocation(
            Path.Combine(_installation, "settings.json"),
            Path.Combine(_installation, "tasks.db"),
            Root)
        {
            LegacyCatalogsPath = CatalogRoot,
        });
        _serverPath = serverPath ?? Path.Combine(_installation, "server.db");
        Server = new SqlListRepository(new SqliteDatabase(_serverPath, name));
        RemoteRepository = new BreakableListRepository(Server);
        services.AddKeyedSingleton<IListRepository>(ServerSync.ServerKey, RemoteRepository);
        services.AddSingleton<ILoggerProvider>(Log);
        configure?.Invoke(services);

        _provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }

    /// <summary>
    /// Takes the stand-in for the server out again, for a test of the production registration. Without a
    /// saved connection, that one has nowhere to connect to.
    /// </summary>
    /// <param name="services">The collection.</param>
    public static void KeepRealRemote(IServiceCollection services)
        => services.Remove(services.Last(service => Equals(service.ServiceKey, ServerSync.ServerKey)));

    /// <summary>
    /// Installs the application on two people's phones, over the same remote database: both have opened it
    /// there, and the first one has a list, <c>Groceries</c>.
    /// </summary>
    /// <param name="configure">Replaces registrations, on both.</param>
    /// <returns>Anna's application and Bob's; dispose of Bob's first.</returns>
    public static async Task<(TempApp Anna, TempApp Bob)> StartSharedAsync(Action<IServiceCollection>? configure = null)
    {
        TempApp anna = new(configure, "Anna");
        TempApp bob = new(configure, "Bob", anna._serverPath);
        await bob.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote);
        await anna.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote);
        await anna.Get<IWorkspaceStore>().CreateAsync("Groceries");
        await anna.Get<IActiveListService>().RefreshAsync();

        return (anna, bob);
    }

    /// <summary>
    /// Sets the application up as one that uses the remote database, and has read it once: there is a copy of it, and
    /// nothing is on screen yet.
    /// </summary>
    /// <param name="names">The names of the lists on the server, which are their identifiers too.</param>
    /// <returns>A task that completes once the copy is there.</returns>
    public async Task KeepServerListsAsync(params string[] names)
    {
        foreach (string name in names)
        {
            await Server.InsertAsync(name, ListKind.List, new TaskList(name));
        }

        await Get<ISettingsService>().UpdateAsync(settings => settings with
        {
            Database = DatabaseKind.Remote,
            RemoteDatabase = new RemoteDatabaseSettings { Host = "h", Database = "d", Username = "u", ProfileName = "Jo" },
        });
        await Get<IWorkspaceStore>().LoadAsync();
        await Get<ICatalogStore>().LoadAsync();
    }

    /// <summary>
    /// Gets the folder earlier versions kept the lists in.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// Gets the folder earlier versions kept the catalogs in; absent until a test writes one.
    /// </summary>
    public string CatalogRoot { get; }

    /// <summary>
    /// Gets what the remote database holds: a second file stands in for it.
    /// </summary>
    public IListRepository Server { get; }

    /// <summary>
    /// Gets how the application reaches <see cref="Server"/>, for a test that wants that to fail.
    /// </summary>
    public BreakableListRepository RemoteRepository { get; }

    /// <summary>
    /// Gets what the application logged.
    /// </summary>
    public RecordingLog Log { get; } = new();

    /// <summary>
    /// Gets the container.
    /// </summary>
    public IServiceProvider Services => _provider;

    /// <summary>
    /// Resolves a service.
    /// </summary>
    /// <typeparam name="T">The service type.</typeparam>
    /// <returns>The service.</returns>
    public T Get<T>()
        where T : notnull
        => _provider.GetRequiredService<T>();

    /// <summary>
    /// Puts a list in the database, as if it had been there before the application started.
    /// </summary>
    /// <param name="json">The list, in the export format.</param>
    public void AddList(string json) => Add(ListKind.List, json);

    /// <summary>
    /// Puts a catalog in the database, as if it had been there before the application started.
    /// </summary>
    /// <param name="json">The catalog, in the export format.</param>
    public void AddCatalog(string json) => Add(ListKind.Catalog, json);

    /// <summary>
    /// Reads one list or catalog back from the database.
    /// </summary>
    /// <param name="kind">Which of the two it is.</param>
    /// <param name="id">Which one.</param>
    /// <returns>What is stored, or <see langword="null"/> when it is not there.</returns>
    public async Task<TaskList?> StoredAsync(ListKind kind, string id)
        => (await Get<IListRepository>().GetAllAsync(kind)).SingleOrDefault(stored => stored.Id == id)?.List;

    /// <summary>
    /// Reads one list back from the phone's own database, whichever is in use.
    /// </summary>
    /// <param name="id">Which one.</param>
    /// <returns>What is stored, or <see langword="null"/> when it is not there.</returns>
    public async Task<TaskList?> LocalAsync(string id)
        => (await _provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Local).GetAllAsync(ListKind.List))
            .SingleOrDefault(stored => stored.Id == id)?.List;

    /// <summary>
    /// Reads the names of everything stored, in order.
    /// </summary>
    /// <param name="kind">The lists or the catalogs.</param>
    /// <returns>The names.</returns>
    public async Task<IReadOnlyList<string>> StoredNamesAsync(ListKind kind)
        => [.. (await Get<IListRepository>().GetAllAsync(kind)).Select(stored => stored.List.Name).Order(StringComparer.Ordinal)];

    /// <summary>
    /// Opens the same database a second time, as another phone would a shared one.
    /// </summary>
    /// <returns>A repository the application knows nothing about.</returns>
    public IListRepository OpenElsewhere() => new SqlListRepository(new SqliteDatabase(Get<DataLocation>().DatabasePath));

    /// <summary>
    /// Makes the database impossible to open: a folder takes its place.
    /// </summary>
    public void BreakDatabase()
    {
        string path = Get<DataLocation>().DatabasePath;
        File.Delete(path);
        Directory.CreateDirectory(path);
    }

    /// <summary>
    /// Makes the settings impossible to save: a folder takes the place of their file.
    /// </summary>
    public void BreakSettings()
    {
        string path = Get<DataLocation>().SettingsPath;
        File.Delete(path);
        Directory.CreateDirectory(path);
    }

    /// <summary>
    /// Writes the settings file, before the settings are loaded.
    /// </summary>
    /// <param name="json">Its content.</param>
    public void WriteSettings(string json) => File.WriteAllText(Get<DataLocation>().SettingsPath, json);

    /// <summary>
    /// Writes a file into an earlier version's lists folder.
    /// </summary>
    /// <param name="fileName">The file's name.</param>
    /// <param name="content">Its content.</param>
    /// <returns>The full path.</returns>
    public string WriteLegacyList(string fileName, string content)
    {
        string path = Path.Combine(Root, fileName);
        File.WriteAllText(path, content);

        return path;
    }

    /// <summary>
    /// Writes a file into an earlier version's catalogs folder.
    /// </summary>
    /// <param name="fileName">The file's name.</param>
    /// <param name="content">Its content.</param>
    /// <returns>The full path.</returns>
    public string WriteLegacyCatalog(string fileName, string content)
    {
        Directory.CreateDirectory(CatalogRoot);
        string path = Path.Combine(CatalogRoot, fileName);
        File.WriteAllText(path, content);

        return path;
    }

    // Blocking is safe: the repository works on the thread pool and never resumes on this thread.
    private void Add(ListKind kind, string json)
        => Get<IListRepository>()
            .InsertAsync(Guid.NewGuid().ToString("N"), kind, Get<ListJsonSerializer>().Deserialize(json))
            .GetAwaiter()
            .GetResult();

    /// <inheritdoc />
    public void Dispose()
    {
        _provider.Dispose();

        try
        {
            if (Directory.Exists(_installation))
            {
                Directory.Delete(_installation, recursive: true);
            }
        }
        catch (IOException)
        {
            // A temporary directory that survives a test run is the operating system's problem.
        }
    }
}
