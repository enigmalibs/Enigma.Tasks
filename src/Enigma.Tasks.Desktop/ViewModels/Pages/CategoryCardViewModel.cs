using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One category of the open list: a name, its rows, how far through it is, and — in edit mode —
/// everything that changes its shape.
/// </summary>
public sealed class CategoryCardViewModel : ViewModelBase
{
    private readonly ChecklistPageViewModel _page;

    /// <summary>
    /// Whether the card is built. Folding is persisted, and restoring a fold while building the
    /// page is not a change worth writing back to the settings file.
    /// </summary>
    private readonly bool _built;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="category">The category this card stands for.</param>
    /// <param name="page">The page it belongs to.</param>
    /// <param name="collapsed">Whether it starts folded.</param>
    public CategoryCardViewModel(TaskCategory category, ChecklistPageViewModel page, bool collapsed)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(page);

        Category = category;
        _page = page;
        IsCollapsed = collapsed;

        foreach (TaskItem item in category.Items)
        {
            Items.Add(new ItemRowViewModel(item, this));
        }

        ToggleCollapsedCommand = new RelayCommand(() => IsCollapsed = !IsCollapsed);
        CheckAllCommand = new RelayCommand(() => _page.SetAllDone(this, done: true));
        UncheckAllCommand = new RelayCommand(() => _page.SetAllDone(this, done: false));

        BeginDragCommand = new RelayCommand(() => _page.BeginDrag(this));
        BeginRenameCommand = new RelayCommand(BeginRename);
        CommitRenameCommand = new RelayCommand(CommitRename);
        CancelRenameCommand = new RelayCommand(CancelRename);
        AddItemCommand = new RelayCommand(AddItem);
        DeleteCommand = new AsyncRelayCommand(() => _page.DeleteCategoryAsync(this));
        MoveUpCommand = new RelayCommand(() => _page.MoveCategory(this, -1), () => CanMoveUp);
        MoveDownCommand = new RelayCommand(() => _page.MoveCategory(this, 1), () => CanMoveDown);

        _built = true;
    }

    /// <summary>
    /// Gets the category this card stands for.
    /// </summary>
    public TaskCategory Category { get; }

    /// <summary>
    /// Gets the rows, in the order they are shown.
    /// </summary>
    public ObservableCollection<ItemRowViewModel> Items { get; } = [];

    /// <summary>
    /// Gets the category's name.
    /// </summary>
    public string Name => Category.Name;

    /// <summary>
    /// Gets a value indicating whether the page is in edit mode.
    /// </summary>
    public bool IsEditing => _page.IsEditing;

    /// <summary>
    /// Gets a value indicating whether the items can be ticked off.
    /// </summary>
    public bool CanTick => _page.CanTick;

    /// <summary>
    /// Gets a value indicating whether the card offers to tick all of its items.
    /// </summary>
    public bool ShowsTickAll => CanTick && IsNotEmpty;

    /// <summary>
    /// Gets what the heading counts: ticked items in a list, items in a catalog.
    /// </summary>
    public string CountText => CanTick ? ProgressText : Messages.Items(Items.Count);

    /// <summary>
    /// Gets or sets a value indicating whether the card is folded.
    /// </summary>
    /// <remarks>
    /// Folding is remembered per list in the settings file: a packing list has eight cards, and
    /// the two you are working through should still be the two that are open tomorrow.
    /// </remarks>
    public bool IsCollapsed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsExpanded));

                if (_built)
                {
                    _page.OnCollapsedChanged();
                }
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the card shows its rows.
    /// </summary>
    public bool IsExpanded => !IsCollapsed;

    /// <summary>
    /// Gets a value indicating whether the category holds no item.
    /// </summary>
    public bool IsEmpty => Items.Count == 0;

    /// <summary>
    /// Gets a value indicating whether the category holds something.
    /// </summary>
    public bool IsNotEmpty => !IsEmpty;

    /// <summary>
    /// Gets or sets a value indicating whether the card's name is being edited in place.
    /// </summary>
    public bool IsRenaming
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsNotRenaming));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the card is showing its name rather than an edit box.
    /// </summary>
    public bool IsNotRenaming => !IsRenaming;

    /// <summary>
    /// Gets or sets what is in the rename box.
    /// </summary>
    public string RenameText { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets or sets what is in the quick-add box.
    /// </summary>
    public string NewItemText { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the "12 / 18" of ticked items.
    /// </summary>
    public string ProgressText
    {
        get
        {
            ListProgress progress = ListProgress.Of(Category);

            return Messages.Progress(progress.Done, progress.Total);
        }
    }

    /// <summary>
    /// Gets the ticked share, as a percentage for the progress bar.
    /// </summary>
    public double ProgressPercent => ListProgress.Of(Category).Ratio * 100d;

    /// <summary>
    /// Gets a value indicating whether every item is ticked — the state the card marks, because
    /// "this one is done" is what the reader scans a packing list for.
    /// </summary>
    public bool IsComplete => ListProgress.Of(Category).IsComplete;

    /// <summary>
    /// Gets or sets a value indicating whether this card is the one being dragged.
    /// </summary>
    public bool IsDragged { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether a dragged card would land above this one.
    /// </summary>
    public bool DropAbove { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether a dragged card would land below this one.
    /// </summary>
    public bool DropBelow { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether a dragged row would land in this (empty) card.
    /// </summary>
    public bool DropInto { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether this card can move up.
    /// </summary>
    public bool CanMoveUp => _page.CanMoveCategory(this, -1);

    /// <summary>
    /// Gets a value indicating whether this card can move down.
    /// </summary>
    public bool CanMoveDown => _page.CanMoveCategory(this, 1);

    /// <summary>Gets the command that folds or unfolds the card.</summary>
    public RelayCommand ToggleCollapsedCommand { get; }

    /// <summary>Gets the command that ticks everything in this category.</summary>
    public RelayCommand CheckAllCommand { get; }

    /// <summary>Gets the command that unticks everything in this category.</summary>
    public RelayCommand UncheckAllCommand { get; }

    /// <summary>Gets the command that picks this card up for a reorder.</summary>
    public RelayCommand BeginDragCommand { get; }

    /// <summary>Gets the command that starts renaming the category in place.</summary>
    public RelayCommand BeginRenameCommand { get; }

    /// <summary>Gets the command that accepts the new name.</summary>
    public RelayCommand CommitRenameCommand { get; }

    /// <summary>Gets the command that abandons the rename.</summary>
    public RelayCommand CancelRenameCommand { get; }

    /// <summary>Gets the command that adds what is in the quick-add box.</summary>
    public RelayCommand AddItemCommand { get; }

    /// <summary>Gets the command that deletes this category.</summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>Gets the command that moves this card up.</summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command that moves this card down.</summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Ticks or unticks one row, through the model.
    /// </summary>
    /// <param name="row">The row that was clicked.</param>
    /// <param name="done">Its new state.</param>
    public void SetItemDone(ItemRowViewModel row, bool done)
    {
        ArgumentNullException.ThrowIfNull(row);

        _page.Toggle(row.Item, done);
        Refresh();
    }

    /// <summary>
    /// Renames one row, through the model.
    /// </summary>
    /// <param name="row">The row being renamed.</param>
    /// <param name="text">Its new label.</param>
    /// <returns><see langword="true"/> when the label actually changed.</returns>
    public bool RenameItem(ItemRowViewModel row, string? text)
    {
        ArgumentNullException.ThrowIfNull(row);

        return _page.RenameItem(row.Item, text);
    }

    /// <summary>
    /// Deletes one row, keeping it for undo.
    /// </summary>
    /// <param name="row">The row to delete.</param>
    public void RemoveItem(ItemRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (_page.RemoveItem(row.Item))
        {
            Items.Remove(row);
            Refresh();
            RefreshMoves();
        }
    }

    /// <summary>
    /// Moves one row up or down.
    /// </summary>
    /// <param name="row">The row to move.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    public void MoveItem(ItemRowViewModel row, int delta)
    {
        ArgumentNullException.ThrowIfNull(row);

        _page.MoveItem(row.Item, delta);
    }

    /// <summary>
    /// Says whether a row can move in a direction, which at a bound means into the neighbouring
    /// category.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when the move would do something.</returns>
    public bool CanMoveItem(ItemRowViewModel row, int delta)
    {
        ArgumentNullException.ThrowIfNull(row);

        return _page.CanMoveItem(row.Item, delta);
    }

    /// <summary>
    /// Picks a row up, so the next pointer move decides where it lands.
    /// </summary>
    /// <param name="row">The row being dragged.</param>
    public void BeginDrag(ItemRowViewModel row) => _page.BeginDrag(row);

    /// <summary>
    /// Raises the property changes every indicator on the card depends on.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsNotEmpty));
        OnPropertyChanged(nameof(ShowsTickAll));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(CanMoveUp));
        OnPropertyChanged(nameof(CanMoveDown));
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Raises the property changes of every row, after something changed them all at once.
    /// </summary>
    public void RefreshItems()
    {
        RefreshMoves();
        Refresh();
    }

    private void RefreshMoves()
    {
        foreach (ItemRowViewModel row in Items)
        {
            row.Refresh();
        }
    }

    private void BeginRename()
    {
        RenameText = Category.Name;
        IsRenaming = true;
    }

    private void CommitRename()
    {
        if (!IsRenaming)
        {
            return;
        }

        IsRenaming = false;

        if (_page.RenameCategory(Category, RenameText))
        {
            OnPropertyChanged(nameof(Name));
        }
    }

    private void CancelRename() => IsRenaming = false;

    private void AddItem()
    {
        if (_page.AddItem(this, NewItemText) is { } item)
        {
            Items.Add(new ItemRowViewModel(item, this));
            NewItemText = string.Empty;
            Refresh();
            RefreshMoves();
        }
    }
}
