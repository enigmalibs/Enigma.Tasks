using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The pick page: a catalog, its items with nothing picked at first, and the button that makes a list
/// of the picked ones, or adds them to the open list.
/// </summary>
public sealed class PickItemsPageViewModel : PageViewModelBase
{
    private readonly IPickSession _session;
    private readonly IActiveCatalogService _catalogs;
    private readonly CatalogOperations _operations;
    private readonly IListActions _actions;
    private readonly IActiveListService _lists;
    private readonly IListEditor _editor;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="session">What the visit starts from, and where it goes next.</param>
    /// <param name="catalogs">The catalogs to pick from.</param>
    /// <param name="operations">The rules a list is built by.</param>
    /// <param name="actions">Stores and opens the new list.</param>
    /// <param name="lists">Opens the list the items go to.</param>
    /// <param name="editor">Adds the items to it.</param>
    public PickItemsPageViewModel(
        IPickSession session,
        IActiveCatalogService catalogs,
        CatalogOperations operations,
        IListActions actions,
        IActiveListService lists,
        IListEditor editor)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(editor);

        _session = session;
        _catalogs = catalogs;
        _operations = operations;
        _actions = actions;
        _lists = lists;
        _editor = editor;

        ConfirmCommand = new AsyncRelayCommand(ConfirmAsync, () => PickedCount > 0);
        CancelCommand = new RelayCommand(_session.Cancel);

        _session.Started += (_, _) => Load();

        Load();
    }

    /// <summary>Gets the catalogs to choose from.</summary>
    public IReadOnlyList<WorkspaceEntry> Catalogs { get; private set => SetProperty(ref field, value); } = [];

    /// <summary>
    /// Gets or sets the catalog picked from. Another one starts the picking afresh.
    /// </summary>
    public WorkspaceEntry? Catalog
    {
        get;
        set
        {
            // The selector writes null while its list is being replaced.
            if (value is null || ReferenceEquals(value, field))
            {
                return;
            }

            // The suggested name follows the catalog until the user types another.
            bool suggested = string.IsNullOrWhiteSpace(Name) || Name == field?.List.Name;
            SetProperty(ref field, value);

            if (suggested)
            {
                Name = value.List.Name;
            }

            ShowItems();
        }
    }

    /// <summary>Gets the heading: a new list, or the list the items are added to.</summary>
    public string Title
        => _session.Target is { } target ? Messages.AddTo(target.List.Name) : Strings.NewListFromCatalogTitle;

    /// <summary>Gets what the button that ends the picking says.</summary>
    public string ConfirmText => MakesList ? Strings.Create : Strings.AddPicked;

    /// <summary>Gets a value indicating whether the items make a new list, which needs a name.</summary>
    public bool MakesList => _session.Target is null;

    /// <summary>Gets a value indicating whether there is no catalog to pick from.</summary>
    public bool HasNoCatalog => Catalogs.Count == 0;

    /// <summary>Gets a value indicating whether there is a catalog to pick from.</summary>
    public bool HasCatalog => !HasNoCatalog;

    /// <summary>Gets or sets the new list's name; blank falls back to the catalog's.</summary>
    public string Name { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Gets one card per category that holds items.</summary>
    public ObservableCollection<PickCategoryViewModel> Categories { get; } = [];

    /// <summary>Gets how many items are picked.</summary>
    public int PickedCount => Categories.Sum(card => card.PickedCount);

    /// <summary>Gets what the header says is picked.</summary>
    public string PickedText => Messages.Picked(PickedCount);

    /// <summary>Gets the command that makes the list; available once an item is picked.</summary>
    public AsyncRelayCommand ConfirmCommand { get; }

    /// <summary>Gets the command that goes back without making anything.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>
    /// Recounts after a card's picks changed.
    /// </summary>
    internal void OnPickChanged()
    {
        OnPropertyChanged(nameof(PickedCount));
        OnPropertyChanged(nameof(PickedText));
        ConfirmCommand.NotifyCanExecuteChanged();
    }

    private void Load()
    {
        Name = string.Empty;
        Catalogs = [.. _catalogs.Entries];
        OnPropertyChanged(nameof(HasNoCatalog));
        OnPropertyChanged(nameof(HasCatalog));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ConfirmText));
        OnPropertyChanged(nameof(MakesList));

        // The same catalog as last time still starts afresh, name included.
        WorkspaceEntry? first = _session.Catalog ?? Catalogs.FirstOrDefault();
        Catalog = first;
        Name = first?.List.Name ?? string.Empty;
        ShowItems();
    }

    private void ShowItems()
    {
        Categories.Clear();

        if (HasCatalog && Catalog is { } catalog)
        {
            IReadOnlySet<string> present = _session.Target is { } target
                ? CatalogOperations.PresentItemIds(target.List, catalog.List)
                : new HashSet<string>();

            foreach (TaskCategory category in catalog.List.Categories.Where(category => category.Items.Count > 0))
            {
                Categories.Add(new PickCategoryViewModel(category, this, present));
            }
        }

        OnPickChanged();
    }

    private async Task ConfirmAsync()
    {
        if (Catalog is not { } catalog)
        {
            return;
        }

        HashSet<string> picked =
            [.. Categories.SelectMany(card => card.Items).Where(row => row.IsPicked).Select(row => row.Item.Id)];

        if (_session.Target is { } target)
        {
            // The editor works on the open list, and a file dropped on the window may have opened another.
            if (!ReferenceEquals(_lists.Current, target))
            {
                _lists.Open(target);
            }

            _editor.AddFromCatalog(catalog.List, picked);
            _session.Finish();
        }
        else if (await _actions.AddAsync(_operations.CreateFromCatalog(catalog.List, picked, Name)) is not null)
        {
            _session.Finish();
        }
    }
}
