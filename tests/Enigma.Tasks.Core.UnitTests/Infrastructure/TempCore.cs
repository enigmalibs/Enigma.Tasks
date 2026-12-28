using System;
using System.Collections.Concurrent;
using Enigma.Tasks.Core.DependencyInjection;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// The shared services as both applications register them, over a temporary installation: what is tested here
/// holds for the two of them.
/// </summary>
public sealed class TempCore : IDisposable, IFailureReporter
{
    private readonly TempWorkspace _workspace = new();
    private readonly ServiceProvider _provider;

    /// <summary>
    /// Initialises a new instance. A changed list is only written when it is asked for.
    /// </summary>
    /// <param name="configure">What an application would add, or replace.</param>
    public TempCore(Action<IServiceCollection>? configure = null)
    {
        Server = new SqlListRepository(new SqliteDatabase(_workspace.Installation + "/server.db", "Jo"));
        RemoteRepository = new BreakableListRepository(Server);

        ServiceCollection services = [];
        services.AddTasksCore(_workspace.Location);
        services.AddSingleton<ILoggerFactory>(Log);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton<IFailureReporter>(this);
        services.AddSingleton<IEditorMessages>(Messages);
        services.AddSingleton<ISecretStore, RecordingSecretStore>();
        services.AddKeyedSingleton<IListRepository>(ServerSync.ServerKey, RemoteRepository);
        services.AddSingleton(provider => new SaveScheduler(
            provider.GetRequiredService<IWorkspaceStore>(),
            TimeSpan.FromMinutes(1),
            provider.GetRequiredService<TimeProvider>()));
        services.AddKeyedSingleton(ListKind.Catalog, (provider, _) => new SaveScheduler(
            provider.GetRequiredService<ICatalogStore>(),
            TimeSpan.FromMinutes(1),
            provider.GetRequiredService<TimeProvider>()));
        configure?.Invoke(services);

        _provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }

    /// <summary>
    /// Gets what the remote database answers from.
    /// </summary>
    public IListRepository Server { get; }

    /// <summary>
    /// Gets the remote database, which fails when the test says so.
    /// </summary>
    public BreakableListRepository RemoteRepository { get; }

    /// <summary>
    /// Gets what was logged.
    /// </summary>
    public RecordingLog Log { get; } = new();

    /// <summary>
    /// Gets what the editors said.
    /// </summary>
    public RecordingEditorMessages Messages { get; } = new();

    /// <summary>
    /// Gets the lists.
    /// </summary>
    public IActiveListService Lists => Get<IActiveListService>();

    /// <summary>
    /// Gets the catalogs.
    /// </summary>
    public IActiveCatalogService Catalogs => Get<IActiveCatalogService>();

    /// <summary>
    /// Gets the store of the lists.
    /// </summary>
    public IWorkspaceStore Store => Get<IWorkspaceStore>();

    /// <summary>
    /// Gets what was reported to the user while nobody was waiting for it.
    /// </summary>
    public ConcurrentQueue<string> Reported { get; } = [];

    /// <summary>
    /// Gets where the installation keeps its data.
    /// </summary>
    public DataLocation Location => _workspace.Location;

    /// <summary>
    /// Gets the local database, as another application that opened the same file sees it.
    /// </summary>
    public IListRepository Elsewhere => new SqlListRepository(new SqliteDatabase(_workspace.Location.DatabasePath));

    /// <summary>
    /// Opens the remote database as somebody else does, from their own device.
    /// </summary>
    /// <param name="name">Who.</param>
    /// <returns>What they see of it.</returns>
    public IListRepository ServerAs(string name)
        => new SqlListRepository(new SqliteDatabase(_workspace.Installation + "/server.db", name));

    void IFailureReporter.Report(string message) => Reported.Enqueue(message);

    /// <summary>
    /// Resolves a service.
    /// </summary>
    /// <typeparam name="T">The service type.</typeparam>
    /// <returns>The service.</returns>
    public T Get<T>()
        where T : notnull
        => _provider.GetRequiredService<T>();

    /// <inheritdoc />
    public void Dispose()
    {
        _provider.Dispose();
        _workspace.Dispose();
    }
}
