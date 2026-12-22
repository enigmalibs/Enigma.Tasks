using System;
using Avalonia.Controls;

namespace Enigma.Tasks.Mobile.Views.Pages;

/// <summary>
/// The Catalogs page: every catalog on the phone.
/// </summary>
public partial class CatalogsPage : ContentPage
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public CatalogsPage() => InitializeComponent();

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
}
