using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One catalog category on the pick page: its items, how many are picked, and a box for all of them.
/// </summary>
public sealed class PickCategoryViewModel : ViewModelBase
{
    private readonly PickItemsPageViewModel _page;
    private bool _batch;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="category">The catalog category.</param>
    /// <param name="page">The page it is on.</param>
    /// <param name="present">The identifiers of the items the list already holds.</param>
    public PickCategoryViewModel(TaskCategory category, PickItemsPageViewModel page, IReadOnlySet<string> present)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(present);

        Name = category.Name;
        _page = page;
        Items = [.. category.Items.Select(item => new PickItemViewModel(item, this, present.Contains(item.Id)))];
        PickableCount = Items.Count(row => row.CanPick);
        ToggleAllCommand = new RelayCommand(ToggleAll, () => CanPick);
    }

    /// <summary>Gets the category's name.</summary>
    public string Name { get; }

    /// <summary>Gets one row per item, in the catalog's order.</summary>
    public IReadOnlyList<PickItemViewModel> Items { get; }

    /// <summary>Gets how many items can be picked: those the list does not hold yet.</summary>
    public int PickableCount { get; }

    /// <summary>Gets a value indicating whether anything here can be picked.</summary>
    public bool CanPick => PickableCount > 0;

    /// <summary>Gets how many items are picked.</summary>
    public int PickedCount => Items.Count(row => row.IsPicked);

    /// <summary>Gets the "2 / 5" the heading shows.</summary>
    public string CountText => Messages.Progress(PickedCount, PickableCount);

    /// <summary>
    /// Gets the state of the box for all items: ticked, empty, or <see langword="null"/> in between.
    /// </summary>
    public bool? AllPicked => PickedCount == PickableCount ? true : PickedCount == 0 ? false : null;

    /// <summary>Gets the command that picks every item, or none once they all are.</summary>
    public RelayCommand ToggleAllCommand { get; }

    /// <summary>
    /// Recounts after an item changed.
    /// </summary>
    internal void OnItemChanged()
    {
        if (_batch)
        {
            return;
        }

        OnPropertyChanged(nameof(PickedCount));
        OnPropertyChanged(nameof(CountText));

        // Raised even when unchanged: the box ticks itself on a click before the command runs, and
        // this puts it back to what is really picked.
        OnPropertyChanged(nameof(AllPicked));
        _page.OnPickChanged();
    }

    private void ToggleAll()
    {
        bool pick = AllPicked != true;
        _batch = true;

        foreach (PickItemViewModel row in Items)
        {
            row.IsTicked = pick;
        }

        _batch = false;
        OnItemChanged();
    }
}
