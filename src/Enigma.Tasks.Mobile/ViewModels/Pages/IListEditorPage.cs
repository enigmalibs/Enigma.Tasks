using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// The page a <see cref="CategoryCardViewModel"/> and its <see cref="ItemRowViewModel"/>s belong to:
/// the Checklist page for a list, the catalog editor for a catalog.
/// </summary>
/// <remarks>
/// The cards and rows only ever reach their page through this, so both pages share them — and every
/// edit they make goes through the page's own editor, to the page's own list.
/// </remarks>
public interface IListEditorPage
{
    /// <summary>
    /// Gets a value indicating whether the items can be ticked: those of a list, not those of a catalog.
    /// </summary>
    bool CanTick { get; }

    /// <summary>
    /// Gets whether the cards and rows show their editing controls.
    /// </summary>
    bool IsEditing { get; }

    /// <summary>
    /// Gets the editor every change of the open list goes through.
    /// </summary>
    IListEditor Editor { get; }

    /// <summary>
    /// Gets the dialogs a rename or a deletion asks through.
    /// </summary>
    IDialogService Dialogs { get; }

    /// <summary>
    /// Folds or unfolds a card, and remembers it.
    /// </summary>
    /// <param name="card">The card whose header was tapped.</param>
    void ToggleCollapsed(CategoryCardViewModel card);

    /// <summary>
    /// Recounts the page's progress after an item was ticked or unticked.
    /// </summary>
    void RefreshProgress();
}
