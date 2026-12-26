using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Mobile.Views.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Mobile.DependencyInjection;

/// <summary>
/// Registers the phone's interface, over the model and its storage.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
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
            services.AddSingleton<ISecretStore, NoSecretStore>();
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
