using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// The item picker: the chosen catalog's items, nothing selected at first, and the button that turns
/// the selection into a new list — or, when adding to a list, into more items for it.
/// </summary>
/// <remarks>
/// When adding, the items the list already holds are shown ticked and locked: they cannot be picked
/// again, and the counts and the select-all leave them out.
/// </remarks>
public sealed class PickItemsPageViewModel : ObservableObject
{
    private static readonly IReadOnlySet<string> NothingPresent = new HashSet<string>();

    private readonly IPickSession _session;
    private readonly IListCatalogActions _actions;
    private readonly IActiveListService _lists;
    private readonly IListEditor _editor;
    private string? _targetName;
    private string? _catalogName;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="session">The pick session: what the items are for, the chosen catalog, the target.</param>
    /// <param name="actions">Writes a new list built from the picked items.</param>
    /// <param name="lists">Opens the new list, or the list the items go to.</param>
    /// <param name="editor">Adds the picked items to the open list.</param>
    public PickItemsPageViewModel(
        IPickSession session,
        IListCatalogActions actions,
        IActiveListService lists,
        IListEditor editor)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(editor);

        _session = session;
        _actions = actions;
        _lists = lists;
        _editor = editor;

        ConfirmCommand = new AsyncRelayCommand(OnConfirmAsync, () => SelectedCount > 0);

        _session.CatalogChosen += (_, _) => Load();

        Load();
    }

    /// <summary>
    /// Gets the page title: "New list", or "Add to" and the list's name.
    /// </summary>
    public string Title => _targetName is null ? Strings.NewList : Format(Strings.AddToListTitle, _targetName);

    /// <summary>
    /// Gets the line under the title, which names the catalog picked from.
    /// </summary>
    public string Subtitle => _catalogName is null ? string.Empty : Format(Strings.FromCatalogCaption, _catalogName);

    /// <summary>
    /// Gets whether the page asks for a name — only when the picked items make a new list.
    /// </summary>
    public bool ShowsName { get; private set => SetProperty(ref field, value); } = true;

    /// <summary>
    /// Gets or sets the new list's name, pre-filled with the catalog's; blank falls back to it.
    /// </summary>
    public string Name { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the confirm button's text: "Create", or "Add".
    /// </summary>
    public string ConfirmText => _targetName is null ? Strings.Create : Strings.Add;

    /// <summary>
    /// Gets one card per catalog category that holds items.
    /// </summary>
    public ObservableCollection<PickCategoryViewModel> Categories { get; } = [];

    /// <summary>
    /// Gets how many items are picked, over every card; locked items do not count.
    /// </summary>
    public int SelectedCount { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the command that turns the picked items into a list, or adds them to one; enabled once
    /// one item is picked.
    /// </summary>
    public AsyncRelayCommand ConfirmCommand { get; }

    /// <summary>
    /// Recounts the picked items after a card's selection changed.
    /// </summary>
    internal void OnSelectionChanged()
    {
        SelectedCount = Categories.Sum(category => category.SelectedCount);
        ConfirmCommand.NotifyCanExecuteChanged();
    }

    private void Load()
    {
        TaskList? catalog = _session.Catalog?.List;
        TaskList? target = _session.Mode == PickMode.AddToList ? _session.Target?.List : null;
        IReadOnlySet<string> present = catalog is not null && target is not null
            ? CatalogOperations.PresentItemIds(target, catalog)
            : NothingPresent;

        Categories.Clear();

        foreach (TaskCategory category in catalog?.Categories ?? [])
        {
            if (category.Items.Count > 0)
            {
                Categories.Add(new PickCategoryViewModel(category, this, present));
            }
        }

        _targetName = target?.Name;
        _catalogName = catalog?.Name;
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(ConfirmText));
        ShowsName = target is null;
        Name = catalog?.Name ?? string.Empty;
        OnSelectionChanged();
    }

    private async Task OnConfirmAsync()
    {
        if (_session.Catalog is not { } catalog)
        {
            return;
        }

        HashSet<string> picked = [.. Categories.SelectMany(category => category.Items)
            .Where(row => row.IsSelected && !row.IsPresent)
            .Select(row => row.Item.Id)];

        if (_session.Mode == PickMode.AddToList && _session.Target is { } target)
        {
            // The editor works on the open list: the one whose Checklist page started the session.
            _lists.Open(target);
            _editor.AddFromCatalog(catalog.List, picked);
        }
        else if (await _actions.CreateFromCatalogAsync(catalog.List, picked, Name) is { } entry)
        {
            _lists.Open(entry);
        }
        else
        {
            return;
        }

        await _session.FinishAsync();
    }

    private static string Format(string format, string argument)
        => string.Format(CultureInfo.CurrentCulture, format, argument);
}
