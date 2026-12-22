using System;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One catalog item on the pick page: its label, and whether it is picked.
/// </summary>
public sealed class PickItemViewModel : ViewModelBase
{
    private readonly PickCategoryViewModel _card;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="item">The catalog item.</param>
    /// <param name="card">The card it is on.</param>
    public PickItemViewModel(TaskItem item, PickCategoryViewModel card)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(card);

        Item = item;
        _card = card;
    }

    /// <summary>Gets the catalog item.</summary>
    public TaskItem Item { get; }

    /// <summary>Gets the item's label.</summary>
    public string Text => Item.Text;

    /// <summary>Gets or sets a value indicating whether the item is picked.</summary>
    public bool IsPicked
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                _card.OnItemChanged();
            }
        }
    }
}
