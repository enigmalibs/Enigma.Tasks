using System;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Legacy;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.DependencyInjection;

/// <summary>
/// Registers what the desktop application and the phone's have in common.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the model, the file formats, the settings, the two databases and the services over them.
        /// </summary>
        /// <param name="location">Where the application keeps its data.</param>
        /// <param name="defaults">The settings of a first start, when they are not the usual ones.</param>
        /// <returns>The same collection, so calls can be chained.</returns>
        /// <remarks>
        /// <para>
        /// All singletons. None of them holds per-window state, the identifier generator's counter must be
        /// shared to stay unique, and the settings service <em>is</em> the application's settings.
        /// </para>
        /// <para>
        /// The application adds what only it can know: logging, an <c>ISecretStore</c> for the password of the
        /// remote database, and how it talks to its user: an <see cref="IFailureReporter"/> and
        /// <see cref="IEditorMessages"/>.
        /// </para>
        /// </remarks>
        public IServiceCollection AddTasksCore(DataLocation location, AppSettings? defaults = null)
        {
            ArgumentNullException.ThrowIfNull(location);

            services.AddSingleton<IListIdGenerator, ListIdGenerator>();
            services.AddSingleton<ListOperations>();
            services.AddSingleton<CatalogOperations>();
            services.AddSingleton<ListJsonSerializer>();
            services.AddSingleton<MarkdownListSerializer>();
            services.AddSingleton<ListTextReader>();

            services.AddSingleton(location);
            services.AddSingleton<ISettingsService>(provider => new SettingsService(
                provider.GetRequiredService<DataLocation>(),
                defaults));

            services.AddSingleton(provider => new SqliteDatabase(provider.GetRequiredService<DataLocation>().DatabasePath));
            services.AddSingleton<PostgresDatabase>();
            services.AddKeyedSingleton<IListRepository>(
                DatabaseKind.Local,
                (provider, _) => new SqlListRepository(provider.GetRequiredService<SqliteDatabase>()));

            // The server as it is, and the same with a copy to go on working from: nothing but the latter two use
            // the former.
            services.AddKeyedSingleton<IListRepository>(
                ServerSync.ServerKey,
                (provider, _) => new SqlListRepository(provider.GetRequiredService<PostgresDatabase>()));
            services.AddSingleton(provider => new ServerCopy(provider.GetRequiredService<DataLocation>().ServerCopyPath));
            services.AddSingleton<ServerStatus>();
            services.AddSingleton(provider => new ServerSync(
                provider.GetRequiredKeyedService<IListRepository>(ServerSync.ServerKey),
                provider.GetRequiredService<ServerCopy>(),
                provider.GetRequiredService<ServerStatus>(),
                provider.GetRequiredService<ISettingsService>(),
                provider.GetRequiredService<IFailureReporter>(),
                provider.GetRequiredService<ILogger<ServerSync>>()));
            services.AddSingleton(provider => new OfflineListRepository(
                provider.GetRequiredKeyedService<IListRepository>(ServerSync.ServerKey),
                provider.GetRequiredService<ServerCopy>(),
                provider.GetRequiredService<ServerSync>(),
                provider.GetRequiredService<ServerStatus>(),
                provider.GetRequiredService<ISettingsService>(),
                provider.GetRequiredService<TimeProvider>(),
                provider.GetRequiredService<ILogger<OfflineListRepository>>()));
            services.AddKeyedSingleton<IListRepository>(
                DatabaseKind.Remote,
                (provider, _) => provider.GetRequiredService<OfflineListRepository>());
            services.AddSingleton<IListRepository>(provider => new ActiveListRepository(
                provider.GetRequiredService<ISettingsService>(),
                provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Local),
                provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Remote)));
            services.AddSingleton<ILegacyImporter, LegacyFileImporter>();

            // The local repository, whichever is in use: an earlier version's files are this machine's.
            services.AddSingleton<IWorkspaceInitializer>(provider => new WorkspaceInitializer(
                provider.GetRequiredService<DataLocation>(),
                provider.GetRequiredService<ISettingsService>(),
                provider.GetRequiredService<ILegacyImporter>(),
                provider.GetRequiredKeyedService<IListRepository>(DatabaseKind.Local),
                provider.GetRequiredService<SqliteDatabase>()));
            services.AddSingleton<IWorkspaceStore, WorkspaceStore>();
            services.AddSingleton<IListReader>(provider => provider.GetRequiredService<IWorkspaceStore>());
            services.AddSingleton<ICatalogStore, CatalogStore>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddSingleton(TimeProvider.System);

            // One for each kind, over its own store: the lists' is the one without a key.
            services.AddSingleton(provider => new SaveScheduler(
                provider.GetRequiredService<IWorkspaceStore>(),
                time: provider.GetRequiredService<TimeProvider>()));
            services.AddKeyedSingleton(ListKind.Catalog, (provider, _) => new SaveScheduler(
                provider.GetRequiredService<ICatalogStore>(),
                time: provider.GetRequiredService<TimeProvider>()));

            services.AddSingleton<IRemoteConnectionTester, PostgresConnectionTester>();
            services.AddSingleton<IRemoteDatabaseService, RemoteDatabaseService>();

            services.AddSingleton<IActiveListService, ActiveListService>();
            services.AddSingleton<IActiveCatalogService, ActiveCatalogService>();
            services.AddSingleton<IKnownCatalogs>(provider => provider.GetRequiredService<IActiveCatalogService>());
            services.AddSingleton<Library>();
            services.AddSingleton<Reconnector>();
            services.AddSingleton<IDatabaseSwitcher, DatabaseSwitcher>();
            services.AddSingleton<ConnectionEditor>();
            services.AddSingleton<IListEditor, ListEditor>();
            services.AddSingleton<ICatalogEditor, CatalogEditor>();
            services.AddSingleton<BackgroundTasks>();
            services.AddSingleton<LastResort>();
            services.AddSingleton<LanguageSwitcher>();

            return services;
        }
    }
}
