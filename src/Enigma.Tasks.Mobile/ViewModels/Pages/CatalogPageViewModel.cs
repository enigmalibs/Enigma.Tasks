using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// The catalog editor: the open catalog's categories and items, always in the editing layout — there
/// is nothing to tick in a catalog, so there is no everyday view to switch from.
/// </summary>
/// <remarks>
/// It shares the Checklist page's <see cref="CategoryCardViewModel"/> and
/// <see cref="ItemRowViewModel"/>, which reach it through <see cref="IListEditorPage"/>; every edit
/// goes through the catalog editor, to the open catalog, and Undo comes with it.
/// </remarks>
public sealed class CatalogPageViewModel : ObservableObject, IListEditorPage, IReorderTarget
{
    private readonly IActiveCatalogService _catalogs;
    private readonly ICatalogActions _actions;
    private readonly ISettingsService _settings;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">Which catalog is open.</param>
    /// <param name="editor">Every change of the open catalog, Undo included.</param>
    /// <param name="actions">Renames and exports the whole catalog.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="settings">Remembers which categories are folded.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public CatalogPageViewModel(
        IActiveCatalogService catalogs,
        ICatalogEditor editor,
        ICatalogActions actions,
        IDialogService dialogs,
        ISettingsService settings,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(background);

        _catalogs = catalogs;
        _background = background;
        Editor = editor;
        _actions = actions;
        Dialogs = dialogs;
        _settings = settings;

        AddCategoryCommand = new AsyncRelayCommand(OnAddCategoryAsync);
        RenameCatalogCommand = new AsyncRelayCommand(OnRenameCatalogAsync);
        ExportCommand = new AsyncRelayCommand(
            () => _catalogs.Current is { } entry ? _actions.ExportAsync(entry) : Task.CompletedTask);

        _catalogs.CurrentChanged += (_, _) => Open();
        _catalogs.EntriesChanged += (_, _) => Title = _catalogs.Current?.List.Name ?? string.Empty;
        Editor.StructureChanged += (_, _) => Sync();

        Open();
    }

    /// <summary>
    /// Gets the page title: the catalog's name.
    /// </summary>
    public string Title { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets one card per category, in the catalog's order.
    /// </summary>
    public ObservableCollection<CategoryCardViewModel> Categories { get; } = [];

    /// <summary>
    /// Gets whether the catalog has no category, which shows the empty state.
    /// </summary>
    public bool IsEmpty
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasCategories));
            }
        }
    } = true;

    /// <summary>
    /// Gets whether the catalog has at least one category.
    /// </summary>
    public bool HasCategories => !IsEmpty;

    /// <summary>
    /// Gets <see langword="true"/>: a catalog is always shown with its editing controls.
    /// </summary>
    public bool IsEditing => true;

    /// <summary>
    /// Gets the command that names a new category and appends it.
    /// </summary>
    public AsyncRelayCommand AddCategoryCommand { get; }

    /// <summary>
    /// Gets the command that renames the catalog.
    /// </summary>
    public AsyncRelayCommand RenameCatalogCommand { get; }

    /// <summary>
    /// Gets the command that exports the catalog as a list file.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <inheritdoc />
    public IListEditor Editor { get; }

    /// <inheritdoc />
    public IDialogService Dialogs { get; }

    /// <inheritdoc />
    public bool CanTake(object dragged) => dragged is CategoryCardViewModel;

    /// <inheritdoc />
    public bool Drop(object dragged, int slotIndex)
        => dragged is CategoryCardViewModel card && Editor.MoveCategoryToSlot(card.Category, slotIndex);

    /// <inheritdoc />
    /// <remarks>The cards fold: an open category is often taller than the screen.</remarks>
    public void SetDragging(bool dragging)
    {
        foreach (CategoryCardViewModel card in Categories)
        {
            card.IsMakingRoom = dragging;
        }
    }

    /// <inheritdoc />
    public void ToggleCollapsed(CategoryCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        card.IsCollapsed = !card.IsCollapsed;

        if (_catalogs.Current is not { } entry)
        {
            return;
        }

        List<string> collapsed = [.. Categories.Where(category => category.IsCollapsed).Select(category => category.Category.Id)];
        string id = entry.Id;

        // A fold that could not be remembered is logged, and not worth interrupting anyone over.
        _background.WatchQuietly(_settings.UpdateAsync(settings => settings.WithCollapsed(id, collapsed)));
    }

    /// <inheritdoc />
    /// <remarks>A catalog has nothing ticked, so there is no progress to recount.</remarks>
    public void RefreshProgress()
    {
    }

    private void Open()
    {
        WorkspaceEntry? entry = _catalogs.Current;
        HashSet<string> collapsed = entry is null ? [] : [.. _settings.Current.CollapsedIn(entry.Id)];

        Categories.Clear();

        foreach (TaskCategory category in entry?.List.Categories ?? [])
        {
            Categories.Add(new CategoryCardViewModel(category, this, collapsed.Contains(category.Id)));
        }

        Title = entry?.List.Name ?? string.Empty;
        IsEmpty = Categories.Count == 0;
    }

    private void Sync()
    {
        IReadOnlyList<TaskCategory> categories = _catalogs.Current?.List.Categories ?? [];

        Categories.SyncWith(categories, card => card.Category, category => new CategoryCardViewModel(category, this), card => card.Sync());

        IsEmpty = Categories.Count == 0;
    }

    private async Task OnAddCategoryAsync()
    {
        string? name = await Dialogs.PromptAsync(Strings.AddCategoryTitle, null, Strings.Create, Strings.CategoryNamePlaceholder);

        if (name is not null)
        {
            Editor.AddCategory(name);
        }
    }

    private async Task OnRenameCatalogAsync()
    {
        if (_catalogs.Current is not { } entry)
        {
            return;
        }

        string? name = await Dialogs.PromptAsync(Strings.RenameCatalogTitle, entry.List.Name, Strings.Rename, Strings.CatalogNamePlaceholder);

        if (name is not null)
        {
            await _actions.RenameAsync(entry, name);
        }
    }
}
