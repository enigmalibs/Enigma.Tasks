using Avalonia.Controls;

namespace Enigma.Tasks.App.Views;

/// <summary>
/// The application's only window: the navigation rail, the current page, and the three overlay
/// hosts the Enigma services draw into.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <remarks>
    /// <c>InitializeComponent</c> rather than <c>AvaloniaXamlLoader.Load(this)</c>: the loader
    /// builds the tree but leaves every <c>x:Name</c> field null, so the three overlay hosts
    /// below would be handed to <c>RegisterHost</c> as nulls and the first dialog, overlay or
    /// notification of the session would fail. The generated method is what assigns them.
    /// </remarks>
    public MainWindow() => InitializeComponent();
}
