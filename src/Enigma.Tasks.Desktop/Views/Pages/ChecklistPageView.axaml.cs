using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Tasks.Desktop.ViewModels.Pages;

namespace Enigma.Tasks.Desktop.Views.Pages;

/// <summary>
/// The open list, ticked off and — in edit mode — restructured.
/// </summary>
/// <remarks>
/// The reordering gesture lives here rather than in the ViewModel, and goes no further than
/// "the pointer is over this row, on this side of it". Where that lands a row is the model's
/// decision, which is what lets every case be tested without a pointer.
/// </remarks>
public partial class ChecklistPageView : UserControl
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ChecklistPageView() => InitializeComponent();

    private ChecklistPageViewModel? Page => DataContext as ChecklistPageViewModel;

    /* ------------------------------------------------------------------ renaming */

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

    /* --------------------------------------------------------------- reordering */

    /// <summary>
    /// Picks up whatever the handle belongs to, and takes the pointer for the rest of the drag.
    /// </summary>
    /// <param name="sender">The handle.</param>
    /// <param name="e">The press.</param>
    private void OnDragHandlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (Page is not { } page || (sender as Control)?.DataContext is not { } source)
        {
            return;
        }

        switch (source)
        {
            case ItemRowViewModel row:
                page.BeginDrag(row);
                break;

            case CategoryCardViewModel card:
                page.BeginDrag(card);
                break;

            default:
                return;
        }

        e.Pointer.Capture(this);
        e.Handled = true;
    }

    /// <summary>
    /// Follows the pointer, telling the page which gap it is over.
    /// </summary>
    /// <param name="e">The movement.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (Page is not { IsDragging: true } page || !ReferenceEquals(e.Pointer.Captured, this))
        {
            return;
        }

        foreach (Visual hit in this.GetVisualsAt(e.GetPosition(this)))
        {
            foreach (Control control in hit.GetSelfAndVisualAncestors().OfType<Control>())
            {
                bool below = e.GetPosition(control).Y > control.Bounds.Height / 2;

                switch (control.DataContext)
                {
                    case ItemRowViewModel row:
                        page.DragOver(row, below);
                        return;

                    case CategoryCardViewModel card:
                        page.DragOver(card, below);
                        return;
                }
            }
        }
    }

    /// <summary>
    /// Drops what was being dragged where the last movement said.
    /// </summary>
    /// <param name="e">The release.</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (Page is { IsDragging: true } page)
        {
            page.Drop();
            e.Pointer.Capture(null);
        }
    }

    /// <summary>
    /// Puts down what was being dragged, unchanged, when the pointer is taken away.
    /// </summary>
    /// <param name="e">The capture loss.</param>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        Page?.CancelDrag();
    }

    /// <summary>
    /// Abandons a drag on Escape, which is what every other application means by it.
    /// </summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Page is { IsDragging: true } page)
        {
            page.CancelDrag();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }
}
