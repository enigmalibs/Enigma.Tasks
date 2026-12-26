using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the page that shows the open list, or the open catalog: one card per category, folding, reordering,
/// and everything structural.
/// </summary>
/// <remarks>
/// <para>
/// A singleton bound to <see cref="IKnownLists.Current"/>: opening another list rebuilds it, so every
/// page Android builds shows the list that is open. A structural change syncs the cards in place instead, so
/// the text box being typed into keeps its focus and the keyboard stays up.
/// </para>
/// <para>
/// It coordinates a page, and each collaborator is one of the page's concerns: the open list and what is done to
/// it, questions, and the folded cards remembered between runs.
/// </para>
/// </remarks>
public abstract class ListPageViewModel : ObservableObject, IListEditorPage, IReorderTarget
{
    private readonly IKnownLists _lists;
    private readonly IListActions _actions;
    private readonly ISettingsService _settings;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">Which list, or which catalog, is open, and what changes it.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="settings">Remembers which cards are folded.</param>
    /// <param name="background">Watches what is not waited for.</param>
    protected ListPageViewModel(
        ListTools tools,
        IDialogService dialogs,
        ISettingsService settings,
        BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(background);

        _lists = tools.Entries;
        _actions = tools.Actions;
        _settings = settings;
        _background = background;
        Editor = tools.Editor;
        Dialogs = dialogs;

        AddCategoryCommand = new AsyncRelayCommand(OnAddCategoryAsync);
        RenameCommand = new AsyncRelayCommand(OnRenameAsync);
        ExportCommand = new AsyncRelayCommand(token => WithOpenedAsync(_actions.ExportAsync, token));
        UntickAllCommand = new RelayCommand(() => Editor.SetAllDone(null, false));

        _lists.CurrentChanged += (_, _) => Open();
        _lists.EntriesChanged += (_, _) => Title = _lists.Current?.List.Name ?? string.Empty;
        Editor.StructureChanged += (_, _) => Sync();
    }

    /// <summary>
    /// Gets the name of what is open, which is the page's header.
    /// </summary>
    public string Title { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <inheritdoc />
    public abstract bool CanTick { get; }

    /// <summary>
    /// Gets what the entry that renames is called, and the dialog it opens.
    /// </summary>
    public abstract string RenameLabel { get; }

    /// <summary>
    /// Gets what the empty state says.
    /// </summary>
    public abstract string EmptyTitle { get; }

    /// <summary>
    /// Gets what the empty state explains.
    /// </summary>
    public abstract string EmptyHint { get; }

    /// <summary>
    /// Gets the whole list's progress as text — "80 / 94".
    /// </summary>
    public string ProgressText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the ticked share as a percentage, for the progress bar.
    /// </summary>
    public double Percent { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether every item is ticked.
    /// </summary>
    public bool IsComplete { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets one card per category, in their order.
    /// </summary>
    public ObservableCollection<CategoryCardViewModel> Categories { get; } = [];

    /// <summary>
    /// Gets a value indicating whether there is no category yet, which shows the empty state.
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
    /// Gets a value indicating whether there is at least one category.
    /// </summary>
    public bool HasCategories => !IsEmpty;

    /// <summary>
    /// Gets or sets a value indicating whether the structural controls are showing. The everyday view of a
    /// list stays a clean checklist; a catalog has nothing to tick, so it has no other view than this one.
    /// </summary>
    public bool IsEditing { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the command that asks for a name and adds a category.
    /// </summary>
    public AsyncRelayCommand AddCategoryCommand { get; }

    /// <summary>
    /// Gets the command that asks for a new name and gives it to what is open.
    /// </summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>
    /// Gets the command that exports what is open as a JSON file.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// Gets the command that unticks every item, ready for the next time.
    /// </summary>
    public RelayCommand UntickAllCommand { get; }

    /// <summary>
    /// Gets the command that adds items picked in a catalog; <see langword="null"/> for a catalog, which is
    /// what they are picked in.
    /// </summary>
    public virtual AsyncRelayCommand? AddFromCatalogCommand => null;

    /// <inheritdoc />
    public IListEditor Editor { get; }

    /// <inheritdoc />
    public IDialogService Dialogs { get; }

    /// <summary>
    /// Gets what the empty box of the dialog that renames says.
    /// </summary>
    protected abstract string NamePlaceholder { get; }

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

        if (_lists.Current is not { } entry)
        {
            return;
        }

        List<string> collapsed = [.. Categories.Where(category => category.IsCollapsed).Select(category => category.Category.Id)];
        string id = entry.Id;

        // A fold that could not be remembered is logged, and not worth interrupting anyone over.
        _background.WatchQuietly(_settings.UpdateAsync(settings => settings.WithCollapsed(id, collapsed)));
    }

    /// <inheritdoc />
    public void RefreshProgress()
    {
        ListProgress progress = _lists.Current is { } entry ? ListProgress.Of(entry.List) : default;

        ProgressText = string.Create(CultureInfo.CurrentCulture, $"{progress.Done} / {progress.Total}");
        Percent = progress.Ratio * 100d;
        IsComplete = progress.IsComplete;
    }

    /// <summary>
    /// Shows what is open now, from scratch. An empty list opens in edit mode: there is nothing to tick until
    /// something is added. A subclass calls it at the end of its constructor.
    /// </summary>
    protected void Open()
    {
        WorkspaceEntry? entry = _lists.Current;
        HashSet<string> collapsed = entry is null ? [] : [.. _settings.Current.CollapsedIn(entry.Id)];

        Categories.Clear();

        foreach (TaskCategory category in entry?.List.Categories ?? [])
        {
            Categories.Add(new CategoryCardViewModel(category, this, collapsed.Contains(category.Id)));
        }

        Title = entry?.List.Name ?? string.Empty;
        IsEmpty = Categories.Count == 0;
        IsEditing = !CanTick || (entry is not null && IsEmpty);
        RefreshProgress();
    }

    /// <summary>
    /// Runs something on the open list; nothing happens when none is.
    /// </summary>
    /// <param name="action">What to run.</param>
    /// <param name="cancellationToken">What the action is cancelled by.</param>
    /// <returns>A task that completes once it has run.</returns>
    protected Task WithOpenedAsync(Func<WorkspaceEntry, CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(action);

        return _lists.Current is { } entry ? action(entry, cancellationToken) : Task.CompletedTask;
    }

    /// <summary>
    /// Brings the cards in step with the list after a structural change, keeping the ones still there.
    /// </summary>
    private void Sync()
    {
        IReadOnlyList<TaskCategory> categories = _lists.Current?.List.Categories ?? [];

        Categories.SyncWith(categories, card => card.Category, category => new CategoryCardViewModel(category, this), card => card.Sync());

        IsEmpty = Categories.Count == 0;
        RefreshProgress();
    }

    private async Task OnAddCategoryAsync(CancellationToken cancellationToken)
    {
        string? name = await Dialogs.PromptAsync(
            Strings.AddCategoryTitle,
            null,
            Strings.Create,
            Strings.CategoryNamePlaceholder,
            cancellationToken);

        if (name is not null)
        {
            Editor.AddCategory(name);
        }
    }

    private Task OnRenameAsync(CancellationToken cancellationToken) => WithOpenedAsync(async (entry, token) =>
    {
        string? name = await Dialogs.PromptAsync(RenameLabel, entry.List.Name, Strings.Rename, NamePlaceholder, token);

        if (name is not null)
        {
            await _actions.RenameAsync(entry, name, token);
        }
    }, cancellationToken);
}
