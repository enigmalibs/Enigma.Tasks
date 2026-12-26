using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One category of the open list or catalog: its card, its rows, and what can be done to it.
/// </summary>
public sealed class CategoryCardViewModel : ObservableObject, IReorderTarget
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="category">The category this card shows.</param>
    /// <param name="page">The page the card sits on.</param>
    /// <param name="collapsed">Whether the card starts folded.</param>
    public CategoryCardViewModel(TaskCategory category, IListEditorPage page, bool collapsed = false)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(page);

        Category = category;
        Page = page;
        IsCollapsed = collapsed;

        ToggleCollapsedCommand = new AsyncRelayCommand(() => page.ToggleCollapsedAsync(this));
        AddItemCommand = new AsyncRelayCommand(OnAddItemAsync);
        RenameCommand = new AsyncRelayCommand(OnRenameAsync);
        DeleteCommand = new AsyncRelayCommand(OnDeleteAsync);
        MoveUpCommand = new RelayCommand(() => page.Editor.MoveCategory(Category, -1));
        MoveDownCommand = new RelayCommand(() => page.Editor.MoveCategory(Category, 1));
        UntickCommand = new RelayCommand(() => page.Editor.SetAllDone(Category, false));

        Sync();
    }

    /// <summary>
    /// Gets the category this card shows.
    /// </summary>
    public TaskCategory Category { get; }

    /// <summary>
    /// Gets the page the card sits on, whose edit mode the card follows.
    /// </summary>
    public IListEditorPage Page { get; }

    /// <summary>
    /// Gets the category's name.
    /// </summary>
    public string Name
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ActionsLabel));
                OnPropertyChanged(nameof(AddItemLabel));
            }
        }
    } = string.Empty;

    /// <summary>
    /// Gets one row per item.
    /// </summary>
    public ObservableCollection<ItemRowViewModel> Items { get; } = [];

    /// <summary>
    /// Gets the category's progress as text — "3 / 18".
    /// </summary>
    public string ProgressText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets how many items the category holds, which is what a catalog's card shows.
    /// </summary>
    public int ItemCount { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether every item of the category is ticked.
    /// </summary>
    public bool IsComplete { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets or sets a value indicating whether the card is folded down to its heading.
    /// </summary>
    public bool IsCollapsed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsExpanded));
                OnPropertyChanged(nameof(ShowsItems));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the card is unfolded.
    /// </summary>
    public bool IsExpanded => !IsCollapsed;

    /// <summary>
    /// Gets or sets a value indicating whether the card is down to its heading while a category is dragged,
    /// folded or not. It is not remembered.
    /// </summary>
    public bool IsMakingRoom
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsItems));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the card shows its rows.
    /// </summary>
    public bool ShowsItems => IsExpanded && !IsMakingRoom;

    /// <summary>
    /// Gets the accessible name of the card's menu button.
    /// </summary>
    public string ActionsLabel => string.Format(CultureInfo.CurrentCulture, Strings.CategoryActionsFor, Name);

    /// <summary>
    /// Gets the accessible name of the button that adds an item, and the title of the dialog it opens.
    /// </summary>
    public string AddItemLabel => string.Format(CultureInfo.CurrentCulture, Strings.AddItemTo, Name);

    /// <summary>
    /// Gets the command that folds or unfolds the card.
    /// </summary>
    public AsyncRelayCommand ToggleCollapsedCommand { get; }

    /// <summary>
    /// Gets the command that asks for a name and adds the item at the end of the category.
    /// </summary>
    public AsyncRelayCommand AddItemCommand { get; }

    /// <summary>
    /// Gets the command that renames the category.
    /// </summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>
    /// Gets the command that deletes the category — asking first when it still holds items.
    /// </summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Gets the command that moves the category up.
    /// </summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>
    /// Gets the command that moves the category down.
    /// </summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Gets the command that unticks every item of the category.
    /// </summary>
    public RelayCommand UntickCommand { get; }

    /// <inheritdoc />
    /// <remarks>A row of any card: that is how an item goes to another category.</remarks>
    public bool CanTake(object dragged) => dragged is ItemRowViewModel;

    /// <inheritdoc />
    public bool Drop(object dragged, int slotIndex)
        => dragged is ItemRowViewModel row && Page.Editor.MoveItemToSlot(row.Item, Category, slotIndex);

    /// <summary>
    /// Re-reads the category after a structural change, keeping the rows of items still there.
    /// </summary>
    public void Sync()
    {
        Name = Category.Name;
        Items.SyncWith(Category.Items, row => row.Item, item => new ItemRowViewModel(item, this), row => row.Sync());
        Refresh();
    }

    /// <summary>
    /// Re-counts the category after a tick.
    /// </summary>
    public void Refresh()
    {
        ListProgress progress = ListProgress.Of(Category);

        ProgressText = string.Create(CultureInfo.CurrentCulture, $"{progress.Done} / {progress.Total}");
        ItemCount = progress.Total;
        IsComplete = progress.IsComplete;
    }

    private async Task OnAddItemAsync()
    {
        string? text = await Page.Dialogs.PromptAsync(AddItemLabel, null, Strings.Add, Strings.ItemPlaceholder);

        if (text is not null)
        {
            Page.Editor.AddItem(Category, text);
        }
    }

    private async Task OnRenameAsync()
    {
        string? name = await Page.Dialogs.PromptAsync(Strings.RenameCategoryTitle, Name, Strings.Rename, Strings.CategoryNamePlaceholder);

        if (name is not null)
        {
            Page.Editor.RenameCategory(Category, name);
        }
    }

    private async Task OnDeleteAsync()
    {
        // An empty category goes at once; one with items asks, because "undo" is easy to miss.
        if (Category.Items.Count > 0)
        {
            bool confirmed = await Page.Dialogs.ConfirmAsync(
                string.Format(CultureInfo.CurrentCulture, Strings.DeleteCategoryTitle, Name),
                Strings.DeleteCategoryMessage(Category.Items.Count),
                Strings.Delete,
                destructive: true);

            if (!confirmed)
            {
                return;
            }
        }

        Page.Editor.RemoveCategory(Category);
    }
}
