using System;
using System.Collections.Generic;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.Navigation;

/// <summary>
/// Default <see cref="IShellNavigation"/>. Builds the rail once and resolves every page from the
/// container.
/// </summary>
public sealed class ShellNavigation : IShellNavigation
{
    private readonly Dictionary<ShellPage, NavigationItem> _items = [];
    private readonly Dictionary<NavigationItem, Func<string>> _names = [];
    private readonly IServiceProvider _services;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance, building the rail.
    /// </summary>
    /// <param name="navigation">The navigation service to drive.</param>
    /// <param name="services">The container pages are resolved from.</param>
    /// <param name="logger">
    /// Receives navigation failures, which the navigation service reports rather than throws —
    /// not subscribing would make them invisible.
    /// </param>
    /// <param name="background">Watches what is not waited for.</param>
    public ShellNavigation(
        INavigationService navigation,
        IServiceProvider services,
        ILogger<ShellNavigation> logger,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(background);

        Service = navigation;
        _services = services;
        _background = background;
        navigation.PageFactory = new ContainerPageFactory(services).Create;
        navigation.NavigationFailed += (_, e) =>
            logger.LogError(e.Exception, "Navigation failed during {Phase}", e.Phase);

        Add(
            navigation.Items,
            ShellPage.Checklist,
            () => Strings.PageChecklist,
            PhosphorIcon.ListChecks,
            typeof(ChecklistPageView),
            typeof(ChecklistPageViewModel));

        Add(
            navigation.Items,
            ShellPage.Lists,
            () => Strings.PageLists,
            PhosphorIcon.Cards,
            typeof(OverviewPageView),
            typeof(ListsPageViewModel));

        Add(
            navigation.Items,
            ShellPage.Catalogs,
            () => Strings.PageCatalogs,
            PhosphorIcon.Books,
            typeof(CatalogsPageView),
            typeof(CatalogsPageViewModel));

        Add(
            navigation.FooterItems,
            ShellPage.Settings,
            () => Strings.PageSettings,
            PhosphorIcon.Gear,
            typeof(SettingsPageView),
            typeof(SettingsPageViewModel));
    }

    /// <inheritdoc />
    public INavigationService Service { get; }

    /// <inheritdoc />
    public ShellPage Current { get; private set; } = ShellPage.Checklist;

    /// <inheritdoc />
    public void Start(ShellPage page) => GoTo(page);

    /// <inheritdoc />
    public void GoTo(ShellPage page)
    {
        if (_items.TryGetValue(page, out NavigationItem? item))
        {
            Service.SelectedItem = item;
            Current = page;
        }
        else if (page == ShellPage.PickItems)
        {
            PickItemsPageView view = _services.GetRequiredService<PickItemsPageView>();
            view.DataContext = _services.GetRequiredService<PickItemsPageViewModel>();

            // Not awaited, like a click on the rail: a failure is reported by NavigationFailed.
            _background.Watch(Service.NavigateToAsync(view));
            Current = page;
        }
    }

    /// <inheritdoc />
    public void ShowLanguage()
    {
        foreach ((NavigationItem item, Func<string> name) in _names)
        {
            item.Header = name();
        }

        if (Service.SelectedItem is { } selected)
        {
            // Not awaited, as in GoTo. The same entry stays selected: it is found by the page's type.
            _background.Watch(Service.NavigateToAsync(Service.PageFactory(selected)));
        }
    }

    private void Add(
        ICollection<NavigationItem> target,
        ShellPage page,
        Func<string> name,
        PhosphorIcon icon,
        Type pageType,
        Type viewModelType)
    {
        NavigationItem item = new()
        {
            Header = name(),
            IconData = PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry(),
            PageType = pageType,
            PageViewModelType = viewModelType,
        };

        _items[page] = item;
        _names[item] = name;
        target.Add(item);
    }
}
