using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One catalog item in the picker: its text and whether it is picked. The whole row toggles it —
/// unless the list already holds the item, which leaves the row ticked and locked.
/// </summary>
public sealed class PickItemViewModel : ObservableObject
{
    private readonly PickCategoryViewModel _card;
    private bool _selected;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="item">The catalog item this row shows.</param>
    /// <param name="card">The card the row sits on.</param>
    /// <param name="present">Whether the list the items go to already holds this one.</param>
    public PickItemViewModel(TaskItem item, PickCategoryViewModel card, bool present = false)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(card);

        Item = item;
        _card = card;
        IsPresent = present;
        _selected = present;
    }

    /// <summary>
    /// Gets the catalog item this row shows.
    /// </summary>
    public TaskItem Item { get; }

    /// <summary>
    /// Gets the item's text.
    /// </summary>
    public string Text => Item.Text;

    /// <summary>
    /// Gets whether the list the items go to already holds this one: shown ticked, greyed and
    /// captioned, and never picked again.
    /// </summary>
    public bool IsPresent { get; }

    /// <summary>
    /// Gets whether the row can be picked.
    /// </summary>
    public bool IsSelectable => !IsPresent;

    /// <summary>
    /// Gets or sets whether the item is picked. A row the list already holds stays ticked.
    /// </summary>
    public bool IsSelected
    {
        get => _selected;
        set
        {
            if (!IsPresent && SetProperty(ref _selected, value))
            {
                _card.OnItemChanged();
            }
        }
    }
}
