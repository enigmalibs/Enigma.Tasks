using System;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;

namespace Enigma.Tasks.Desktop.Navigation;

/// <summary>
/// Builds the pages, each with its ViewModel attached.
/// </summary>
public interface IPageFactory
{
    /// <summary>
    /// Builds the page an item of the rail leads to.
    /// </summary>
    /// <param name="item">The item the rail selected.</param>
    /// <returns>The page, with its <see cref="Control.DataContext"/> already set.</returns>
    Control Create(NavigationItem item);

    /// <summary>
    /// Builds a page that is not in the rail.
    /// </summary>
    /// <param name="page">The page's type.</param>
    /// <param name="viewModel">Its ViewModel's type.</param>
    /// <returns>The page, with its <see cref="Control.DataContext"/> already set.</returns>
    Control Create(Type page, Type viewModel);
}
