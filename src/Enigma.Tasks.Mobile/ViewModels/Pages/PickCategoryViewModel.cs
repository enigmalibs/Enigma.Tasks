using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One catalog category in the picker: its rows, how many are picked, and a select-all checkbox.
/// </summary>
/// <remarks>
/// Rows whose item the list already holds are locked; the count and the select-all only ever
/// consider the rows that can be picked.
/// </remarks>
public sealed class PickCategoryViewModel : ObservableObject
{
    private readonly PickItemsPageViewModel _page;
    private bool _batch;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="category">The catalog category this card shows.</param>
    /// <param name="page">The picker the card sits on.</param>
    /// <param name="present">The identifiers of the catalog items the list already holds.</param>
    public PickCategoryViewModel(TaskCategory category, PickItemsPageViewModel page, IReadOnlySet<string> present)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(present);

        Category = category;
        _page = page;

        foreach (TaskItem item in category.Items)
        {
            Items.Add(new PickItemViewModel(item, this, present.Contains(item.Id)));
        }

        ToggleAllCommand = new RelayCommand(OnToggleAll);

        Refresh();
    }

    /// <summary>
    /// Gets the catalog category this card shows.
    /// </summary>
    public TaskCategory Category { get; }

    /// <summary>
    /// Gets the category's name.
    /// </summary>
    public string Name => Category.Name;

    /// <summary>
    /// Gets one row per item, in the catalog's order.
    /// </summary>
    public ObservableCollection<PickItemViewModel> Items { get; } = [];

    /// <summary>
    /// Gets whether any row can be picked; a card whose items are all in the list has none.
    /// </summary>
    public bool HasSelectable => Items.Any(row => row.IsSelectable);

    /// <summary>
    /// Gets how many of the card's pickable rows are picked.
    /// </summary>
    public int SelectedCount { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the picked count over the pickable rows: "3 / 12".
    /// </summary>
    public string CountText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the select-all checkbox's state: ticked when every pickable row is picked (or there is
    /// none left to pick), empty when none is, and in between (<see langword="null"/>) otherwise.
    /// </summary>
    public bool? AllSelected { get; private set; }

    /// <summary>
    /// Gets the accessible name of the select-all checkbox.
    /// </summary>
    public string SelectAllLabel => string.Format(CultureInfo.CurrentCulture, Strings.SelectAllIn, Name);

    /// <summary>
    /// Gets the command that picks every pickable row, or none once every one is picked.
    /// </summary>
    public RelayCommand ToggleAllCommand { get; }

    /// <summary>
    /// Recounts after one of the card's rows changed.
    /// </summary>
    internal void OnItemChanged()
    {
        if (_batch)
        {
            return;
        }

        Refresh();
        _page.OnSelectionChanged();
    }

    private void OnToggleAll()
    {
        bool select = AllSelected != true;

        _batch = true;

        try
        {
            foreach (PickItemViewModel row in Items.Where(row => row.IsSelectable))
            {
                row.IsSelected = select;
            }
        }
        finally
        {
            _batch = false;
        }

        OnItemChanged();
    }

    private void Refresh()
    {
        int selectable = Items.Count(row => row.IsSelectable);
        int selected = Items.Count(row => row.IsSelectable && row.IsSelected);

        SelectedCount = selected;
        CountText = string.Create(CultureInfo.CurrentCulture, $"{selected} / {selectable}");

        // Raised every time, not only on a change: the checkbox ticks itself on a tap before the
        // command runs, and this is what puts it back to the state the selection actually has.
        AllSelected = selected == selectable ? true : selected == 0 ? false : null;
        OnPropertyChanged(nameof(AllSelected));
    }
}
