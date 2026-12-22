using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Enigma.Tasks.Mobile.Views.Pages;

/// <summary>
/// The catalog editor: the open catalog's categories and their items.
/// </summary>
public partial class CatalogPage : ContentPage
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public CatalogPage() => InitializeComponent();

    /// <summary>
    /// Hands the page's ViewModel to its command bar, which the navigation bar shows outside this
    /// page's own tree — see <see cref="ListsPage"/>.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        CommandBar.DataContext = DataContext;
    }

    /// <summary>
    /// Puts the cursor back in the quick-add box whose "+" was tapped.
    /// </summary>
    /// <param name="sender">The "+" button.</param>
    /// <param name="e">The event data.</param>
    private void OnQuickAddClick(object? sender, RoutedEventArgs e) => QuickAddFocus.Restore(sender);
}
