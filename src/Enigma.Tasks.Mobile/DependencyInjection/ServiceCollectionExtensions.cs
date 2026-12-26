using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Legacy;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Mobile.DependencyInjection;

/// <summary>
/// Registers the application's services, in two layers: the model and its storage, then the
/// interface over them.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the model, the file format, the settings and the database the lists
        /// and catalogs are in.
        /// </summary>
        /// <returns>The same collection.</returns>
        public IServiceCollection AddTasksCore()
        {
            services.AddSingleton(AppPaths.Defaults());
            services.AddSingleton<IListIdGenerator, ListIdGenerator>();
            services.AddSingleton<ListOperations>();
            services.AddSingleton<CatalogOperations>();
            services.AddSingleton<ListJsonSerializer>();
            services.AddSingleton<MarkdownListSerializer>();
            services.AddSingleton<ListTextReader>();

            // A phone follows its own light and dark setting until told otherwise.
            services.AddSingleton<ISettingsService>(provider => new SettingsService(
                provider.GetRequiredService<DataLocation>(),
                new AppSettings { Theme = ThemePreference.System }));

            services.AddSingleton(provider => new SqliteDatabase(provider.GetRequiredService<DataLocation>().DatabasePath));
            services.AddSingleton<PostgresDatabase>();
            services.AddKeyedSingleton<IListRepository>(
                DatabaseKind.Local,
                (provider, _) => new SqlListRepository(provider.GetRequiredService<SqliteDatabase>()));
            services.AddKeyedSingleton<IListRepository>(
                DatabaseKind.Remote,
                (provider, _) => new SqlListRepository(provider.GetRequiredService<PostgresDatabase>()));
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
            services.AddSingleton<ICatalogStore, CatalogStore>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddSingleton(provider => new SaveScheduler(provider.GetRequiredService<IWorkspaceStore>()));

            services.AddSingleton<ISecretStore, NoSecretStore>();
            services.AddSingleton<IRemoteConnectionTester, PostgresConnectionTester>();
            services.AddSingleton<IRemoteDatabaseService, RemoteDatabaseService>();

            return services;
        }

        /// <summary>
        /// Registers the shell, its services, the pages and their ViewModels.
        /// </summary>
        /// <returns>The same collection.</returns>
        /// <remarks>
        /// ViewModels are singletons and views transient, so an activity re-created by Android builds
        /// a fresh tree around the state it had. The dialog and notification services are registered
        /// once and exposed twice — as their interface to the ViewModels that ask, and as themselves
        /// to the shell that draws them.
        /// </remarks>
        public IServiceCollection AddTasksMobile()
        {
            services.AddLogging();
            services.AddSingleton<IFailureReporter, NotificationFailureReporter>();
            services.AddSingleton<BackgroundTasks>();
            services.AddSingleton<LastResort>();
            services.AddSingleton<IActiveListService, ActiveListService>();
            services.AddSingleton<ListCatalogActions>();
            services.AddSingleton<IListActions>(provider => provider.GetRequiredService<ListCatalogActions>());
            services.AddSingleton<IListCatalogActions>(provider => provider.GetRequiredService<ListCatalogActions>());
            services.AddSingleton<IListEditor, ListEditor>();
            services.AddSingleton<IActiveCatalogService, ActiveCatalogService>();
            services.AddSingleton<IDatabaseSwitcher, DatabaseSwitcher>();
            services.AddSingleton<ICatalogActions, CatalogActions>();
            services.AddSingleton<ICatalogEditor, CatalogEditor>();
            services.AddSingleton<IPickSession, PickSession>();

            services.AddSingleton<DialogService>();
            services.AddSingleton<IDialogService>(provider => provider.GetRequiredService<DialogService>());
            services.AddSingleton<NotificationService>();
            services.AddSingleton<INotificationService>(provider => provider.GetRequiredService<NotificationService>());
            services.AddSingleton<StorageFilePicker>();
            services.AddSingleton<IFilePicker>(provider => provider.GetRequiredService<StorageFilePicker>());

            services.AddSingleton<IPageFactory, ContainerPageFactory>();
            services.AddSingleton<INavigationService, NavigationService>();

            services.AddSingleton<ShellViewModel>();
            services.AddSingleton<ListsPageViewModel>();
            services.AddSingleton<ChecklistPageViewModel>();
            services.AddSingleton<SettingsPageViewModel>();
            services.AddSingleton<BackupViewModel>();
            services.AddSingleton<CatalogsPageViewModel>();
            services.AddSingleton<CatalogPageViewModel>();
            services.AddSingleton<ChooseCatalogPageViewModel>();
            services.AddSingleton<PickItemsPageViewModel>();
            services.AddSingleton<RemoteDatabasePageViewModel>();

            services.AddTransient<ShellView>();
            services.AddTransient<ListsPage>();
            services.AddTransient<ChecklistPage>();
            services.AddTransient<SettingsPage>();
            services.AddTransient<CatalogsPage>();
            services.AddTransient<CatalogPage>();
            services.AddTransient<ChooseCatalogPage>();
            services.AddTransient<PickItemsPage>();
            services.AddTransient<RemoteDatabasePage>();

            return services;
        }
    }
}
