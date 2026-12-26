using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.Services.Secrets;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views;
using Enigma.Tasks.Desktop.Views.Pages;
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
        /// Registers the window, the pages, their ViewModels, and what is the desktop's own under them: the log
        /// file and the system's password store.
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
            services.AddSingleton<ICommandRunner, ProcessCommandRunner>();
            services.AddSingleton(provider => DesktopSecretStore.Create(
                provider.GetRequiredService<DataLocation>(),
                provider.GetRequiredService<ICommandRunner>()));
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
