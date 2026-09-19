using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.App.Resources;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.App.ViewModels.Pages;

/// <summary>
/// One category of the open list: a name, its rows, and how far through it is.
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

    /// <summary>Gets the command that folds or unfolds the card.</summary>
    public RelayCommand ToggleCollapsedCommand { get; }

    /// <summary>Gets the command that ticks everything in this category.</summary>
    public RelayCommand CheckAllCommand { get; }

    /// <summary>Gets the command that unticks everything in this category.</summary>
    public RelayCommand UncheckAllCommand { get; }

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
    /// Raises the property changes every indicator on the card depends on.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsComplete));
    }

    /// <summary>
    /// Raises the property changes of every row, after something changed them all at once.
    /// </summary>
    public void RefreshItems()
    {
        foreach (ItemRowViewModel row in Items)
        {
            row.Refresh();
        }

        Refresh();
    }
}
