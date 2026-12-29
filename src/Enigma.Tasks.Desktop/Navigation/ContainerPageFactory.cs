using System;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Desktop.Navigation;

/// <summary>
/// Default <see cref="IPageFactory"/>: resolves a page from the container instead of
/// <c>Activator.CreateInstance</c>, so both the view and its ViewModel can take constructor
/// dependencies.
/// </summary>
public sealed class ContainerPageFactory : IPageFactory
{
    private readonly IServiceProvider _services;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="services">The container pages are resolved from.</param>
    public ContainerPageFactory(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
    }

    /// <inheritdoc />
    public Control Create(NavigationItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return Create(item.PageType, item.PageViewModelType);
    }

    /// <inheritdoc />
    public Control Create(Type page, Type viewModel)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(viewModel);

        Control control = (Control)_services.GetRequiredService(page);
        control.DataContext = _services.GetRequiredService(viewModel);

        return control;
    }
}
