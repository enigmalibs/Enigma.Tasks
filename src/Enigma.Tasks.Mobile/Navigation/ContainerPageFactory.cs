using System;
using Avalonia.Controls;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// Default <see cref="IPageFactory"/>: resolves the view and its ViewModel from the container.
/// </summary>
/// <remarks>
/// Views are transient and ViewModels singletons, deliberately: Android can re-create the activity
/// during a session, and each re-creation builds a fresh visual tree that re-attaches the ViewModels
/// it had before, so the pages' state survives while the old tree does not leak. Taking the
/// provider is the one place the container is asked for something by name — the price of
/// navigating by page rather than wiring every view into every ViewModel.
/// </remarks>
public sealed class ContainerPageFactory : IPageFactory
{
    private readonly IServiceProvider _services;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="services">The container the pages and their ViewModels come from.</param>
    public ContainerPageFactory(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
    }

    /// <inheritdoc />
    public Page Create(ShellPage page) => page switch
    {
        ShellPage.Lists => Bind<OverviewPage, ListsPageViewModel>(),
        ShellPage.Checklist => Bind<ListPage, ChecklistPageViewModel>(),
        ShellPage.Settings => Bind<SettingsPage, SettingsPageViewModel>(),
        ShellPage.Catalogs => Bind<OverviewPage, CatalogsPageViewModel>(),
        ShellPage.Catalog => Bind<ListPage, CatalogPageViewModel>(),
        ShellPage.ChooseCatalog => Bind<ChooseCatalogPage, ChooseCatalogPageViewModel>(),
        ShellPage.PickItems => Bind<PickItemsPage, PickItemsPageViewModel>(),
        ShellPage.RemoteDatabase => Bind<RemoteDatabasePage, RemoteDatabasePageViewModel>(),
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "Unknown page."),
    };

    private TView Bind<TView, TViewModel>()
        where TView : Page
        where TViewModel : class
    {
        TView view = _services.GetRequiredService<TView>();
        TViewModel viewModel = _services.GetRequiredService<TViewModel>();
        view.DataContext = viewModel;

        if (viewModel is ILeavable leavable)
        {
            view.NavigatedFrom += (_, _) => leavable.OnLeft();
        }

        return view;
    }
}
