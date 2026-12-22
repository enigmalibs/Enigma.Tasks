using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One row of the checklist: a label, a box to tick, and — in edit mode — the controls that
/// rename, move and delete it.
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

        BeginDragCommand = new RelayCommand(() => _category.BeginDrag(this));
        BeginRenameCommand = new RelayCommand(BeginRename);
        CommitRenameCommand = new RelayCommand(CommitRename);
        CancelRenameCommand = new RelayCommand(CancelRename);
        DeleteCommand = new RelayCommand(() => _category.RemoveItem(this));
        MoveUpCommand = new RelayCommand(() => _category.MoveItem(this, -1), () => CanMoveUp);
        MoveDownCommand = new RelayCommand(() => _category.MoveItem(this, 1), () => CanMoveDown);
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
    /// Gets a value indicating whether the page is in edit mode, which is what reveals this row's
    /// structural controls.
    /// </summary>
    public bool IsEditing => _category.IsEditing;

    /// <summary>
    /// Gets a value indicating whether the row shows its tick box.
    /// </summary>
    public bool ShowsTick => IsNotRenaming && _category.CanTick;

    /// <summary>
    /// Gets a value indicating whether the row shows its label alone, as in a catalog.
    /// </summary>
    public bool ShowsText => IsNotRenaming && !_category.CanTick;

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
    /// Gets or sets a value indicating whether the row is being renamed in place.
    /// </summary>
    public bool IsRenaming
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsNotRenaming));
                OnPropertyChanged(nameof(ShowsTick));
                OnPropertyChanged(nameof(ShowsText));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the row is showing its label rather than an edit box.
    /// </summary>
    public bool IsNotRenaming => !IsRenaming;

    /// <summary>
    /// Gets or sets what is in the rename box.
    /// </summary>
    public string RenameText { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether this row is the one being dragged.
    /// </summary>
    public bool IsDragged { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether a dragged row would land above this one.
    /// </summary>
    public bool DropAbove { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether a dragged row would land below this one.
    /// </summary>
    public bool DropBelow { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether this row can move up — which, at the top of a category,
    /// means into the one above.
    /// </summary>
    public bool CanMoveUp => _category.CanMoveItem(this, -1);

    /// <summary>
    /// Gets a value indicating whether this row can move down.
    /// </summary>
    public bool CanMoveDown => _category.CanMoveItem(this, 1);

    /// <summary>Gets the command that picks this row up for a keyboard-free reorder.</summary>
    public RelayCommand BeginDragCommand { get; }

    /// <summary>Gets the command that starts renaming this row in place.</summary>
    public RelayCommand BeginRenameCommand { get; }

    /// <summary>Gets the command that accepts the new label.</summary>
    public RelayCommand CommitRenameCommand { get; }

    /// <summary>Gets the command that abandons the rename.</summary>
    public RelayCommand CancelRenameCommand { get; }

    /// <summary>Gets the command that deletes this row.</summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>Gets the command that moves this row up.</summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command that moves this row down.</summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Raises the property changes for a row whose model or surroundings changed.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(IsDone));
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(CanMoveUp));
        OnPropertyChanged(nameof(CanMoveDown));
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    private void BeginRename()
    {
        RenameText = Item.Text;
        IsRenaming = true;
    }

    private void CommitRename()
    {
        if (!IsRenaming)
        {
            return;
        }

        IsRenaming = false;

        if (_category.RenameItem(this, RenameText))
        {
            OnPropertyChanged(nameof(Text));
        }
    }

    private void CancelRename() => IsRenaming = false;
}
