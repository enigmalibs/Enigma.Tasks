using System;
using Avalonia.Controls;

namespace Enigma.Tasks.Mobile.Views.Pages;

/// <summary>
/// The open list, or the open catalog: its categories and their items.
/// </summary>
public partial class ListPage : ContentPage
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ListPage() => InitializeComponent();

    /// <summary>
    /// Hands the page's ViewModel to its command bar, which is shown inside the navigation bar's
    /// template and so does not inherit the page's DataContext.
    /// </summary>
    /// <param name="e">The event data.</param>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        CommandBar.DataContext = DataContext;
    }
}
