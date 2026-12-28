using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The application's real container over a temporary installation, so a test never touches the real
/// settings file, the real database or the real keyring.
/// </summary>
/// <remarks>
/// Everything is the production registration, except where the data is, the remote repository, and whatever
/// would ask the user something: those are registered again last, so they win.
/// </remarks>
public sealed class TempApp : IDisposable
{
    private readonly string _installation;
    private readonly string _serverPath;
    private readonly ServiceProvider _provider;

    /// <summary>
    /// Initialises a new instance and creates the folders.
    /// </summary>
    /// <param name="saveDelay">How long the scheduler waits before writing; short by default.</param>
    /// <param name="name">Whose lists are read from the remote database.</param>
    /// <param name="serverPath">What stands in for the remote database; a file of its own by default.</param>
    /// <param name="time">What everything but the saving goes by; the real clock by default.</param>
    public TempApp(
        TimeSpan? saveDelay = null,
        string name = "Jo",
        string? serverPath = null,
        TimeProvider? time = null)
    {
        _installation = Path.Combine(Path.GetTempPath(), "enigma-tasks-app-tests", Guid.NewGuid().ToString("N"));
        Root = Path.Combine(_installation, "lists");
        Directory.CreateDirectory(Root);

        _serverPath = serverPath ?? Path.Combine(_installation, "server.db");
        Server = new SqlListRepository(new SqliteDatabase(_serverPath, name));
        RemoteRepository = new BreakableListRepository(Server);

        ServiceCollection services = new();
        App.ConfigureServices(services);
        services.AddSingleton(new DataLocation(
            Path.Combine(_installation, "settings.json"),
            Path.Combine(_installation, "tasks.db"),
            Root));
        services.AddKeyedSingleton<IListRepository>(ServerSync.ServerKey, RemoteRepository);
        services.AddSingleton<ILoggerProvider>(Log);
        services.AddSingleton(time ?? TimeProvider.System);
        services.AddSingleton<ISecretStore>(Secrets);
        services.AddSingleton<IRemoteConnectionTester>(Tester);
        services.AddSingleton<IInfoBarService>(InfoBar);
        services.AddSingleton<IContentDialogService, ScriptedContentDialogService>();
        services.AddSingleton<IFilePicker, ScriptedFilePicker>();
        services.AddSingleton<IShellNavigation, RecordingShellNavigation>();
        services.AddSingleton(provider => new SaveScheduler(
            provider.GetRequiredService<IWorkspaceStore>(),
            saveDelay ?? TimeSpan.FromMilliseconds(20)));
        services.AddKeyedSingleton(ListKind.Catalog, (provider, _) => new SaveScheduler(
            provider.GetRequiredService<ICatalogStore>(),
            saveDelay ?? TimeSpan.FromMilliseconds(20)));

        _provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }

    /// <summary>
    /// Gets the folder version 1 kept its list files in; also somewhere to export to.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// Gets the model operations.
    /// </summary>
    public ListOperations Operations => Get<ListOperations>();

    /// <summary>
    /// Gets the JSON serializer, for a test that wants to read a written file back.
    /// </summary>
    public ListJsonSerializer Json => Get<ListJsonSerializer>();

    /// <summary>
    /// Gets the settings service.
    /// </summary>
    public ISettingsService Settings => Get<ISettingsService>();

    /// <summary>
    /// Gets where everything is.
    /// </summary>
    public DataLocation Location => Get<DataLocation>();

    /// <summary>
    /// Gets the local database, for a test that wants to know what was really stored.
    /// </summary>
    public IListRepository Repository => _provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Local);

    /// <summary>
    /// Gets what the remote database holds: a second file stands in for it.
    /// </summary>
    public IListRepository Server { get; }

    /// <summary>
    /// Gets how the application reaches <see cref="Server"/>, for a test that wants that to fail.
    /// </summary>
    public BreakableListRepository RemoteRepository { get; }

    /// <summary>
    /// Gets what the application runs first.
    /// </summary>
    public IWorkspaceInitializer Initializer => Get<IWorkspaceInitializer>();

    /// <summary>
    /// Gets the workspace store.
    /// </summary>
    public IWorkspaceStore Store => Get<IWorkspaceStore>();

    /// <summary>
    /// Gets the save scheduler.
    /// </summary>
    public SaveScheduler Scheduler => Get<SaveScheduler>();

    /// <summary>
    /// Gets the service the pages observe.
    /// </summary>
    public IActiveListService Lists => Get<IActiveListService>();

    /// <summary>
    /// Gets the rules that go between lists and catalogs.
    /// </summary>
    public CatalogOperations CatalogRules => Get<CatalogOperations>();

    /// <summary>
    /// Gets the catalog store.
    /// </summary>
    public ICatalogStore CatalogStore => Get<ICatalogStore>();

    /// <summary>
    /// Gets the service the catalog pages observe.
    /// </summary>
    public IActiveCatalogService Catalogs => Get<IActiveCatalogService>();

    /// <summary>
    /// Gets where the remote database's password is kept: in memory, never in the real keyring.
    /// </summary>
    public RecordingSecretStore Secrets { get; } = new();

    /// <summary>
    /// Gets what answers a connection test.
    /// </summary>
    public ScriptedConnectionTester Tester { get; } = new();

    /// <summary>
    /// Gets the remote connection.
    /// </summary>
    public IRemoteDatabaseService Remote => Get<IRemoteDatabaseService>();

    /// <summary>
    /// Gets what moves the application from one database to the other.
    /// </summary>
    public IDatabaseSwitcher Switcher => Get<IDatabaseSwitcher>();

    /// <summary>
    /// Gets what the application said in the info bar on its own account. A test that builds a ViewModel with
    /// an info bar of its own finds the rest there.
    /// </summary>
    public RecordingInfoBarService InfoBar { get; } = new();

    /// <summary>
    /// Gets what the application logged.
    /// </summary>
    public RecordingLog Log { get; } = new();

    /// <summary>
    /// Resolves a service of the application.
    /// </summary>
    /// <typeparam name="T">The service type.</typeparam>
    /// <returns>The service.</returns>
    public T Get<T>()
        where T : notnull
        => _provider.GetRequiredService<T>();

    /// <summary>
    /// Builds one more instance of something the application is made of.
    /// </summary>
    /// <typeparam name="T">What to build.</typeparam>
    /// <param name="doubles">
    /// What it is given instead of the application's own, in the order of its constructor. The container
    /// supplies the rest.
    /// </param>
    /// <returns>The instance.</returns>
    public T Create<T>(params object[] doubles) => ActivatorUtilities.CreateInstance<T>(_provider, doubles);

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

        await Settings.UpdateAsync(settings => settings with
        {
            Database = DatabaseKind.Remote,
            RemoteDatabase = new RemoteDatabaseSettings { Host = "h", Database = "d", Username = "u", ProfileName = "Jo" },
        });
        await Store.LoadAsync();
        await CatalogStore.LoadAsync();
    }

    /// <summary>
    /// Installs the application on somebody else's computer, over the same remote database.
    /// </summary>
    /// <param name="name">Their name.</param>
    /// <returns>Their application, to dispose of before this one.</returns>
    public TempApp OpenServerAs(string name) => new(name: name, serverPath: _serverPath);

    /// <summary>
    /// Builds the database card over this installation.
    /// </summary>
    /// <param name="infoBar">Where the outcome is recorded.</param>
    /// <param name="dialogs">What the user answers.</param>
    /// <returns>The card.</returns>
    public DatabaseViewModel BuildDatabaseCard(IInfoBarService infoBar, IContentDialogService dialogs)
        => Create<DatabaseViewModel>(infoBar, dialogs);

    /// <summary>
    /// Builds the backup commands over this installation.
    /// </summary>
    /// <param name="picker">What the file dialogs answer.</param>
    /// <param name="infoBar">Where the outcome is recorded.</param>
    /// <returns>The commands.</returns>
    public BackupViewModel BuildBackup(IFilePicker picker, IInfoBarService infoBar)
        => Create<BackupViewModel>(picker, infoBar);

    /// <summary>
    /// Builds the action layer over this installation.
    /// </summary>
    /// <param name="picker">What the file dialogs answer.</param>
    /// <param name="infoBar">Where the outcome is recorded.</param>
    /// <returns>The actions.</returns>
    public IListActions BuildActions(IFilePicker picker, IInfoBarService infoBar)
        => Create<ListActions>(picker, infoBar);

    /// <summary>
    /// Builds the catalogs' action layer over this installation.
    /// </summary>
    /// <param name="picker">What the file dialogs answer.</param>
    /// <param name="infoBar">Where the outcome is recorded.</param>
    /// <returns>The actions.</returns>
    public ICatalogActions BuildCatalogActions(IFilePicker picker, IInfoBarService infoBar)
        => Create<CatalogActions>(picker, infoBar);

    /// <summary>
    /// The lists, with actions and an editor that report to a test's own InfoBar.
    /// </summary>
    /// <param name="picker">Answers the actions' file questions.</param>
    /// <param name="infoBar">Records what is reported.</param>
    /// <returns>The tools.</returns>
    public ListTools BuildTools(IFilePicker picker, IInfoBarService infoBar)
        => new(Lists, BuildActions(picker, infoBar), BuildEditor(infoBar));

    /// <summary>
    /// The catalogs, with actions and an editor that report to a test's own InfoBar.
    /// </summary>
    /// <param name="picker">Answers the actions' file questions.</param>
    /// <param name="infoBar">Records what is reported.</param>
    /// <returns>The tools.</returns>
    public CatalogTools BuildCatalogTools(IFilePicker picker, IInfoBarService infoBar)
        => new(Catalogs, BuildCatalogActions(picker, infoBar), Create<CatalogEditor>(new InfoBarEditorMessages(infoBar)));

    /// <summary>
    /// What links the lists with the catalogs, over a test's own doubles.
    /// </summary>
    /// <param name="picker">Answers the actions' file questions.</param>
    /// <param name="infoBar">Records what is reported.</param>
    /// <param name="shell">Records the pages asked for.</param>
    /// <returns>The actions.</returns>
    public IListCatalogActions BuildListCatalogActions(IFilePicker picker, IInfoBarService infoBar, IShellNavigation shell)
        => new ListCatalogActions(
            new PickSession(shell, BuildTools(picker, infoBar), CatalogRules),
            BuildCatalogActions(picker, infoBar),
            CatalogRules,
            infoBar);

    /// <summary>
    /// Builds the structural editor over this installation.
    /// </summary>
    /// <param name="infoBar">Where a deletion is announced.</param>
    /// <returns>The editor.</returns>
    public IListEditor BuildEditor(IInfoBarService infoBar) => Create<ListEditor>(new InfoBarEditorMessages(infoBar));

    /// <summary>
    /// Opens the same database a second time, as another computer would a shared one.
    /// </summary>
    /// <returns>A repository the application knows nothing about.</returns>
    public IListRepository OpenElsewhere() => new SqlListRepository(new SqliteDatabase(Location.DatabasePath));

    /// <summary>
    /// Waits for the settings to change and to have been written. To be called before what changes them.
    /// </summary>
    /// <returns>A task that completes once the file holds the next change.</returns>
    public Task NextSettingsChangeAsync()
    {
        TaskCompletionSource changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Settings.Changed += OnChanged;

        return changed.Task.WaitAsync(TestContext.Current.CancellationToken);

        void OnChanged(object? sender, EventArgs e)
        {
            Settings.Changed -= OnChanged;
            changed.SetResult();
        }
    }

    /// <summary>
    /// Makes the database impossible to open: a folder takes its place.
    /// </summary>
    public void BreakDatabase()
    {
        File.Delete(Location.DatabasePath);
        Directory.CreateDirectory(Location.DatabasePath);
    }

    /// <summary>
    /// Makes the settings impossible to save: a folder takes the place of their file.
    /// </summary>
    public void BreakSettings()
    {
        File.Delete(Location.SettingsPath);
        Directory.CreateDirectory(Location.SettingsPath);
    }

    /// <summary>
    /// Reads a list back from the database.
    /// </summary>
    /// <param name="id">Which list.</param>
    /// <param name="kind">Whether it is a list or a catalog.</param>
    /// <returns>What is stored, or <see langword="null"/> when it is not there.</returns>
    public async Task<TaskList?> StoredAsync(string id, ListKind kind = ListKind.List)
        => (await Repository.GetAllAsync(kind)).SingleOrDefault(stored => stored.Id == id)?.List;

    /// <summary>
    /// Writes a file into version 1's folder.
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
        Scheduler.DisposeAsync().AsTask().GetAwaiter().GetResult();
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
