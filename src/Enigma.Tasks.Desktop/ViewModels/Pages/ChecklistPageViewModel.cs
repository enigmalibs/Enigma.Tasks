using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The open list: its name, how far through it is, a card per category to tick off — and, once
/// edit mode is on, everything that changes its shape.
/// </summary>
/// <remarks>
/// <para>
/// Every change goes through the model and then asks <see cref="IActiveListService.Touch"/> for a
/// save. Nothing here writes a file itself, and nothing here decides what a move or a toggle
/// means — that is the model's job, and the model is shared with the web app a list may come
/// from.
/// </para>
/// <para>
/// Structural controls are hidden until edit mode is on. A packing list is read far more often
/// than it is restructured, and ninety rows carrying five buttons each is not a list anyone can
/// read.
/// </para>
/// <para>
/// Not sealed so <see cref="CatalogEditorViewModel"/> can edit a catalog with the same cards and the
/// same gestures; a catalog has nothing to tick, which is what <see cref="CanTick"/> says.
/// </para>
/// </remarks>
public class ChecklistPageViewModel : PageViewModelBase
{
    private readonly IKnownLists _lists;
    private readonly ISettingsService _settings;
    private readonly IListEditor _editor;
    private readonly IContentDialogService _dialogs;
    private readonly IEntryActions _actions;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">Which list is open, and what changes it.</param>
    /// <param name="settings">Remembers the folded cards and whether edit mode is on.</param>
    /// <param name="dialogs">Asks before a deletion that cannot be seen at a glance.</param>
    /// <param name="picking">Picks items for the list in a catalog.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public ChecklistPageViewModel(
        ListTools tools,
        ISettingsService settings,
        IContentDialogService dialogs,
        IPickSession picking,
        BackgroundTasks background)
        : this(tools, settings, dialogs, background, canTick: true)
    {
        ArgumentNullException.ThrowIfNull(picking);

        AddFromCatalogCommand = new RelayCommand(() =>
        {
            if (_lists.Current is { } entry)
            {
                picking.StartAddTo(entry);
            }
        });
    }

    /// <summary>
    /// Initialises a new instance over lists or over catalogs.
    /// </summary>
    /// <param name="tools">Which list, or which catalog, is open, and what changes it.</param>
    /// <param name="settings">Remembers the folded cards and whether edit mode is on.</param>
    /// <param name="dialogs">Asks before a deletion that cannot be seen at a glance.</param>
    /// <param name="background">Watches what is not waited for.</param>
    /// <param name="canTick">
    /// Whether there is something to tick; when there is not, the page is always in edit mode.
    /// </param>
    protected ChecklistPageViewModel(
        ListTools tools,
        ISettingsService settings,
        IContentDialogService dialogs,
        BackgroundTasks background,
        bool canTick)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(background);

        _lists = tools.Entries;
        _editor = tools.Editor;
        _actions = tools.Actions;
        _settings = settings;
        _dialogs = dialogs;
        _background = background;

        CanTick = canTick;
        IsEditing = !canTick || settings.Current.EditMode;

        CheckAllCommand = new RelayCommand(() => SetAllDone(category: null, done: true));
        UncheckAllCommand = new RelayCommand(() => SetAllDone(category: null, done: false));
        ToggleEditCommand = new RelayCommand(() => IsEditing = !IsEditing, () => CanTick);
        AddCategoryCommand = new RelayCommand(AddCategory);
        RenameListCommand = new AsyncRelayCommand(RenameListAsync);
        UndoCommand = new RelayCommand(Undo, () => _editor.CanUndo);

        Drag = new ReorderDrag(_editor, Categories);

        _lists.CurrentChanged += (_, _) => Sync();
        Drag.Moved += (_, _) => Sync();
        _editor.ItemsAdded += (_, _) => Sync();

        Sync();
    }

    /// <summary>
    /// Gets one card per category of the open list.
    /// </summary>
    public ObservableCollection<CategoryCardViewModel> Categories { get; } = [];

    /// <summary>
    /// Gets what is being dragged on the page, and where it would drop.
    /// </summary>
    public ReorderDrag Drag { get; }

    /// <summary>
    /// Gets a value indicating whether a list is open.
    /// </summary>
    public bool HasList => _lists.Current is not null;

    /// <summary>
    /// Gets a value indicating whether the page shows its "nothing open" state.
    /// </summary>
    public bool HasNoList => !HasList;

    /// <summary>
    /// Gets a value indicating whether a list is open but holds no category yet.
    /// </summary>
    public bool IsEmptyList => HasList && Categories.Count == 0;

    /// <summary>
    /// Gets a value indicating whether items can be ticked off: in a list, never in a catalog.
    /// </summary>
    public bool CanTick { get; }

    /// <summary>
    /// Gets what the rename button and its dialog say.
    /// </summary>
    public virtual string RenameLabel => Strings.RenameList;

    /// <summary>
    /// Gets what the page says when there is no category yet.
    /// </summary>
    public virtual string EmptyTitle => Strings.EmptyListTitle;

    /// <summary>
    /// Gets the command that leaves the page, where there is somewhere to go back to.
    /// </summary>
    public virtual RelayCommand? BackCommand => null;

    /// <summary>
    /// Gets a value indicating whether the page shows a back button.
    /// </summary>
    public bool CanGoBack => BackCommand is not null;

    /// <summary>
    /// Gets or sets a value indicating whether the structural controls are shown.
    /// </summary>
    /// <remarks>
    /// Remembered between runs: someone who is building a list is usually still building it the
    /// next time they open the application.
    /// </remarks>
    public bool IsEditing
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(EditLabel));
                RefreshCards();

                if (CanTick)
                {
                    _background.WatchQuietly(_settings.UpdateAsync(settings => settings with { EditMode = value }));
                }
            }
        }
    }

    /// <summary>
    /// Gets what the edit-mode button says it will do.
    /// </summary>
    public string EditLabel => IsEditing ? Strings.EditOff : Strings.EditOn;

    /// <summary>
    /// Gets the open list's name, or the empty state's title.
    /// </summary>
    public string Title => _lists.Current?.List.Name ?? Strings.NoListTitle;

    /// <summary>
    /// Gets the "80 / 94" the header shows.
    /// </summary>
    public string ProgressText
    {
        get
        {
            ListProgress progress = Progress;

            return Messages.Progress(progress.Done, progress.Total);
        }
    }

    /// <summary>
    /// Gets the ticked share, as a percentage for the header's progress bar.
    /// </summary>
    public double ProgressPercent => Progress.Ratio * 100d;

    /// <summary>
    /// Gets a value indicating whether the whole list is ticked off.
    /// </summary>
    public bool IsComplete => Progress.IsComplete;

    /// <summary>
    /// Gets the list being edited, if any.
    /// </summary>
    public WorkspaceEntry? Entry => _lists.Current;

    /// <summary>Gets the command that ticks the whole list.</summary>
    public RelayCommand CheckAllCommand { get; }

    /// <summary>Gets the command that unticks the whole list — the one that makes a list reusable.</summary>
    public RelayCommand UncheckAllCommand { get; }

    /// <summary>Gets the command that shows or hides the structural controls.</summary>
    public RelayCommand ToggleEditCommand { get; }

    /// <summary>Gets the command that adds a category at the end of the list.</summary>
    public RelayCommand AddCategoryCommand { get; }

    /// <summary>Gets the command that picks items for the list in a catalog; a catalog has none.</summary>
    public RelayCommand? AddFromCatalogCommand { get; }

    /// <summary>Gets the command that renames the list.</summary>
    public AsyncRelayCommand RenameListCommand { get; }

    /// <summary>Gets the command that puts back the last thing deleted.</summary>
    public RelayCommand UndoCommand { get; }

    private ListProgress Progress => _lists.Current is { } entry ? ListProgress.Of(entry.List) : default;

    /* ------------------------------------------------------------------- ticking */

    /// <summary>
    /// Ticks or unticks one item and schedules a save.
    /// </summary>
    /// <param name="item">The item that was clicked.</param>
    /// <param name="done">Its new state.</param>
    public void Toggle(TaskItem item, bool done)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (CanTick && _editor.Toggle(item, done))
        {
            RaiseProgressChanged();
        }
    }

    /// <summary>
    /// Ticks or unticks everything, in one category or in the whole list.
    /// </summary>
    /// <param name="category">The card to change, or <see langword="null"/> for the whole list.</param>
    /// <param name="done">The state to set.</param>
    /// <returns>How many items actually changed.</returns>
    public int SetAllDone(CategoryCardViewModel? category, bool done)
    {
        int changed = CanTick ? _editor.SetAllDone(category?.Category, done) : 0;

        if (changed == 0)
        {
            return 0;
        }

        foreach (CategoryCardViewModel card in category is null ? Categories : [category])
        {
            card.RefreshItems();
        }

        RaiseProgressChanged();

        return changed;
    }

    /* --------------------------------------------------------------- structure */

    /// <summary>
    /// Adds an item to a category.
    /// </summary>
    /// <param name="card">The card to add to.</param>
    /// <param name="text">The item's label; a blank one is refused.</param>
    /// <returns>The new item, or <see langword="null"/> when nothing was added.</returns>
    public TaskItem? AddItem(CategoryCardViewModel card, string? text)
    {
        ArgumentNullException.ThrowIfNull(card);

        TaskItem? item = _editor.AddItem(card.Category, text);

        if (item is not null)
        {
            RaiseProgressChanged();
        }

        return item;
    }

    /// <summary>
    /// Renames an item.
    /// </summary>
    /// <param name="item">The item to rename.</param>
    /// <param name="text">Its new label.</param>
    /// <returns><see langword="true"/> when the label actually changed.</returns>
    public bool RenameItem(TaskItem item, string? text) => _editor.RenameItem(item, text);

    /// <summary>
    /// Deletes an item, keeping it for undo.
    /// </summary>
    /// <param name="item">The item to delete.</param>
    /// <returns><see langword="true"/> when it was deleted.</returns>
    public bool RemoveItem(TaskItem item)
    {
        if (!_editor.RemoveItem(item))
        {
            return false;
        }

        RaiseProgressChanged();
        UndoCommand.NotifyCanExecuteChanged();

        return true;
    }

    /// <summary>
    /// Moves an item up or down, hopping into the neighbouring category at a bound.
    /// </summary>
    /// <param name="item">The item to move.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    public void MoveItem(TaskItem item, int delta)
    {
        if (_editor.MoveItem(item, delta))
        {
            Sync();
        }
    }

    /// <summary>
    /// Says whether an item can move in a direction.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when the move would do something.</returns>
    public bool CanMoveItem(TaskItem item, int delta)
    {
        if (_lists.Current is not { } entry || ListOperations.Locate(entry.List, item?.Id) is not { } found)
        {
            return false;
        }

        int next = found.Index + delta;

        if (next >= 0 && next < found.Category.Items.Count)
        {
            return true;
        }

        int neighbour = found.CategoryIndex + delta;

        return neighbour >= 0 && neighbour < entry.List.Categories.Count;
    }

    /// <summary>
    /// Renames a category.
    /// </summary>
    /// <param name="category">The category to rename.</param>
    /// <param name="name">Its new name.</param>
    /// <returns><see langword="true"/> when the name actually changed.</returns>
    public bool RenameCategory(TaskCategory category, string? name) => _editor.RenameCategory(category, name);

    /// <summary>
    /// Deletes a category, asking first when it would take items with it.
    /// </summary>
    /// <param name="card">The card to delete.</param>
    /// <param name="cancellationToken">Closes the question, and the category stays.</param>
    /// <returns>A task that completes once the category is gone, or the dialog dismissed.</returns>
    public async Task DeleteCategoryAsync(CategoryCardViewModel card, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(card);

        int items = card.Items.Count;

        if (items > 0)
        {
            bool confirmed = await Dialogs.ConfirmAsync(
                _dialogs,
                Strings.ConfirmDeleteCategoryTitle,
                Messages.ConfirmDeleteCategory(card.Category.Name, items),
                Strings.ConfirmDelete,
                cancellationToken);

            if (!confirmed)
            {
                return;
            }
        }

        if (_editor.RemoveCategory(card.Category))
        {
            Categories.Remove(card);
            OnPropertyChanged(nameof(IsEmptyList));
            RaiseProgressChanged();
            RefreshCards();
            UndoCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    /// Moves a category up or down.
    /// </summary>
    /// <param name="card">The card to move.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    public void MoveCategory(CategoryCardViewModel card, int delta)
    {
        ArgumentNullException.ThrowIfNull(card);

        if (_editor.MoveCategory(card.Category, delta))
        {
            Sync();
        }
    }

    /// <summary>
    /// Says whether a card can move in a direction.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    /// <returns><see langword="true"/> when the move would do something.</returns>
    public bool CanMoveCategory(CategoryCardViewModel card, int delta)
    {
        if (_lists.Current is not { } entry || card is null)
        {
            return false;
        }

        int index = entry.List.Categories.IndexOf(card.Category);
        int next = index + delta;

        return index >= 0 && next >= 0 && next < entry.List.Categories.Count;
    }

    /* -------------------------------------------------------------------- state */

    /// <summary>
    /// Writes the folded cards of the open list into the settings.
    /// </summary>
    /// <remarks>
    /// Not waited for on purpose: folding a card must not wait for a file, and the settings
    /// service serialises its own writes. A failure to remember a fold is logged, and not worth
    /// interrupting anyone over.
    /// </remarks>
    public void OnCollapsedChanged()
    {
        if (_lists.Current is not { } entry)
        {
            return;
        }

        IReadOnlyList<string> folded =
            [.. Categories.Where(card => card.IsCollapsed).Select(card => card.Category.Id)];

        _background.WatchQuietly(_settings.UpdateAsync(settings => settings.WithCollapsed(entry.Id, folded)));
    }

    /// <summary>
    /// Brings the cards in step with the open list, after another one is opened, or after its structure
    /// changed in a way that moved things between cards. What is still there keeps its card and its row.
    /// </summary>
    private void Sync()
    {
        IReadOnlyList<TaskCategory> categories = _lists.Current?.List.Categories ?? [];
        IReadOnlyList<string> folded = _lists.Current is { } entry ? _settings.Current.CollapsedIn(entry.Id) : [];

        Categories.SyncWith(
            categories,
            card => card.Category,
            category => new CategoryCardViewModel(category, this, folded.Contains(category.Id)),
            card => card.Sync());

        OnPropertyChanged(nameof(HasList));
        OnPropertyChanged(nameof(HasNoList));
        OnPropertyChanged(nameof(IsEmptyList));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Entry));
        RaiseProgressChanged();
        UndoCommand.NotifyCanExecuteChanged();
    }

    private void AddCategory()
    {
        if (_editor.AddCategory(Strings.NewCategoryName) is not { } category)
        {
            return;
        }

        CategoryCardViewModel card = new(category, this, collapsed: false);
        Categories.Add(card);

        OnPropertyChanged(nameof(IsEmptyList));
        RefreshCards();

        // Straight into renaming it: a category called "New category" is never what anyone
        // wanted, and the next thing they would do is rename it anyway.
        card.BeginRenameCommand.Execute(null);
    }

    private async Task RenameListAsync(CancellationToken cancellationToken)
    {
        if (_lists.Current is not { } entry)
        {
            return;
        }

        string? name = await Dialogs.PromptAsync(_dialogs, RenameLabel, entry.List.Name, null, cancellationToken);

        if (!string.IsNullOrWhiteSpace(name) && await _actions.RenameAsync(entry, name, cancellationToken))
        {
            OnPropertyChanged(nameof(Title));
        }
    }

    private void Undo()
    {
        if (_editor.Undo())
        {
            Sync();
        }
    }

    private void RefreshCards()
    {
        foreach (CategoryCardViewModel card in Categories)
        {
            card.Refresh();
            card.RefreshItems();
        }
    }

    private void RaiseProgressChanged()
    {
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsComplete));
    }
}
