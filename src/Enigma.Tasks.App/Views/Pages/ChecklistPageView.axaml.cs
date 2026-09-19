using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Enigma.Tasks.App.ViewModels.Pages;

namespace Enigma.Tasks.App.Views.Pages;

/// <summary>
/// The open list, ticked off and — in edit mode — restructured.
/// </summary>
public partial class ChecklistPageView : UserControl
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ChecklistPageView() => InitializeComponent();

    /// <summary>
    /// Puts the caret in a rename box the moment it appears, with the old text selected.
    /// </summary>
    /// <param name="sender">The box.</param>
    /// <param name="e">Ignored.</param>
    /// <remarks>
    /// Focus is a view concern — a ViewModel that focused a control would be a ViewModel that
    /// knows about controls — so it lives here, in the four lines it actually takes.
    /// </remarks>
    private void OnRenameBoxAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is TextBox box)
        {
            box.Focus();
            box.SelectAll();
        }
    }

    /// <summary>
    /// Commits a rename when the box loses focus, which is what clicking elsewhere means.
    /// </summary>
    /// <param name="sender">The box.</param>
    /// <param name="e">Ignored.</param>
    private void OnRenameBoxLostFocus(object? sender, RoutedEventArgs e)
    {
        switch ((sender as Control)?.DataContext)
        {
            case ItemRowViewModel row:
                row.CommitRenameCommand.Execute(null);
                break;

            case CategoryCardViewModel card:
                card.CommitRenameCommand.Execute(null);
                break;
        }
    }
}
