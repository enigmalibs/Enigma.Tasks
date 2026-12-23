using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// The application's real container, with its data folder moved into a temporary directory that goes
/// away with the test.
/// </summary>
/// <remarks>
/// Everything is the production registration except <see cref="DataLocation"/>, registered again
/// last so it wins: a test must never read or write the developer's own lists.
/// </remarks>
public sealed class TempApp : IDisposable
{
    private readonly string _installation;
    private readonly ServiceProvider _provider;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="configure">Replaces registrations — a test double — after the production ones.</param>
    public TempApp(Action<IServiceCollection>? configure = null)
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
        configure?.Invoke(services);

        _provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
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
