using System;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One catalog item on the pick page: its label, and whether it is picked. One the list already holds
/// is shown ticked, and stays so.
/// </summary>
public sealed class PickItemViewModel : ViewModelBase
{
    private readonly PickCategoryViewModel _card;
    private bool _ticked;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="item">The catalog item.</param>
    /// <param name="card">The card it is on.</param>
    /// <param name="isPresent">Whether the list the items go to already holds it.</param>
    public PickItemViewModel(TaskItem item, PickCategoryViewModel card, bool isPresent = false)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(card);

        Item = item;
        _card = card;
        IsPresent = isPresent;
        _ticked = isPresent;
    }

    /// <summary>Gets the catalog item.</summary>
    public TaskItem Item { get; }

    /// <summary>Gets the item's label.</summary>
    public string Text => Item.Text;

    /// <summary>Gets a value indicating whether the list the items go to already holds this one.</summary>
    public bool IsPresent { get; }

    /// <summary>Gets a value indicating whether the item can be picked.</summary>
    public bool CanPick => !IsPresent;

    /// <summary>Gets a value indicating whether the item is picked.</summary>
    public bool IsPicked => CanPick && _ticked;

    /// <summary>
    /// Gets or sets a value indicating whether the row is ticked: picked, or already in the list.
    /// </summary>
    public bool IsTicked
    {
        get => _ticked;
        set
        {
            if (CanPick && SetProperty(ref _ticked, value))
            {
                _card.OnItemChanged();
            }
        }
    }
}
