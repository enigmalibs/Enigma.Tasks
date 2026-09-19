using System;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.App.ViewModels.Pages;

/// <summary>
/// One row of the checklist: a label and a box to tick.
/// </summary>
public sealed class ItemRowViewModel : ViewModelBase
{
    private readonly CategoryCardViewModel _category;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="item">The item this row stands for.</param>
    /// <param name="category">The card holding it.</param>
    public ItemRowViewModel(TaskItem item, CategoryCardViewModel category)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(category);

        Item = item;
        _category = category;
    }

    /// <summary>
    /// Gets the item this row stands for.
    /// </summary>
    public TaskItem Item { get; }

    /// <summary>
    /// Gets the label shown to the user.
    /// </summary>
    public string Text => Item.Text;

    /// <summary>
    /// Gets or sets a value indicating whether the item is ticked.
    /// </summary>
    /// <remarks>
    /// The value is read straight from the model rather than mirrored into a field: the model is
    /// the truth, and "check everything" changes it under a hundred rows at once.
    /// </remarks>
    public bool IsDone
    {
        get => Item.Done;
        set
        {
            if (Item.Done != value)
            {
                _category.SetItemDone(this, value);
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Raises the property changes for a row whose model was changed from elsewhere.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(IsDone));
    }
}
