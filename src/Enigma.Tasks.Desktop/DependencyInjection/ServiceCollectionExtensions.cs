using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.Services.Secrets;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Diagnostics;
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
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.DependencyInjection;

/// <summary>
/// Composition root helpers for the desktop application.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the six Enigma.Avalonia.Desktop services. The library ships no registration
        /// extension of its own, so this is it.
        /// </summary>
        /// <returns>The same collection, so calls can be chained.</returns>
        public IServiceCollection AddEnigmaDesktopServices()
        {
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IContentDialogService, ContentDialogService>();
            services.AddSingleton<IOverlayService, OverlayService>();
            services.AddSingleton<IInfoBarService, InfoBarService>();
            services.AddSingleton<IFileDialogService, FileDialogService>();
            services.AddSingleton<IFolderDialogService, FolderDialogService>();

            return services;
        }

        /// <summary>
        /// Registers the model layer: identifiers, operations, the two serializers, the
        /// settings and the database.
        /// </summary>
        /// <returns>The same collection, so calls can be chained.</returns>
        /// <remarks>
        /// All singletons. None of them holds per-window state, the identifier generator's
        /// counter must be shared to stay unique, and the settings service <em>is</em> the
        /// application's settings.
        /// </remarks>
        public IServiceCollection AddTasksCore()
        {
            services.AddSingleton<IListIdGenerator, ListIdGenerator>();
            services.AddSingleton<ListOperations>();
            services.AddSingleton<CatalogOperations>();
            services.AddSingleton<ListJsonSerializer>();
            services.AddSingleton<MarkdownListSerializer>();
            services.AddSingleton<ListTextReader>();

            services.AddSingleton(AppPaths.Defaults());
            services.AddSingleton<ISettingsService, SettingsService>();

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

            services.AddSingleton<ICommandRunner, ProcessCommandRunner>();
            services.AddSingleton(provider => DesktopSecretStore.Create(
                provider.GetRequiredService<DataLocation>(),
                provider.GetRequiredService<ICommandRunner>()));
            services.AddSingleton<IRemoteConnectionTester, PostgresConnectionTester>();
            services.AddSingleton<IRemoteDatabaseService, RemoteDatabaseService>();

            return services;
        }

        /// <summary>
        /// Registers the window, the pages and their ViewModels.
        /// </summary>
        /// <remarks>
        /// Views are transient and ViewModels are singletons on purpose: navigating back to a
        /// page builds a fresh control but re-attaches the ViewModel it had, so the page keeps
        /// its state while the visual tree does not leak.
        /// </remarks>
        /// <returns>The same collection, so calls can be chained.</returns>
        public IServiceCollection AddTasksApp()
        {
            services.AddLogging();
            services.AddSingleton<ILoggerProvider>(provider => new FileLoggerProvider(
                provider.GetRequiredService<DataLocation>().LogPath));
            services.AddSingleton<IFailureReporter, InfoBarFailureReporter>();
            services.AddSingleton<BackgroundTasks>();
            services.AddSingleton<LastResort>();
            services.AddSingleton<IActiveListService, ActiveListService>();
            services.AddSingleton<IShellNavigation, ShellNavigation>();
            services.AddSingleton<IFilePicker, FilePicker>();
            services.AddSingleton<IListActions, ListActions>();
            services.AddSingleton<IListEditor, ListEditor>();
            services.AddSingleton<IActiveCatalogService, ActiveCatalogService>();
            services.AddSingleton<IDatabaseSwitcher, DatabaseSwitcher>();
            services.AddSingleton<ICatalogActions, CatalogActions>();
            services.AddSingleton<ICatalogEditor, CatalogEditor>();
            services.AddSingleton<IPickSession, PickSession>();

            services.AddSingleton<MainWindow>();
            services.AddSingleton<MainWindowViewModel>();

            services.AddTransient<ChecklistPageView>();
            services.AddTransient<ListsPageView>();
            services.AddTransient<CatalogsPageView>();
            services.AddTransient<PickItemsPageView>();
            services.AddTransient<SettingsPageView>();

            services.AddSingleton<ChecklistPageViewModel>();
            services.AddSingleton<ListsPageViewModel>();
            services.AddSingleton<CatalogEditorViewModel>();
            services.AddSingleton<CatalogsPageViewModel>();
            services.AddSingleton<PickItemsPageViewModel>();
            services.AddSingleton<DatabaseViewModel>();
            services.AddSingleton<BackupViewModel>();
            services.AddSingleton<SettingsPageViewModel>();

            return services;
        }
    }
}
