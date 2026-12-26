using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Lists page: every list on the phone, with its progress, and the commands that create,
/// open, rename, duplicate and delete them.
/// </summary>
/// <remarks>
/// A singleton that lives as long as the application, so its subscriptions to the active-list
/// service are never detached.
/// </remarks>
public sealed class ListsPageViewModel : ObservableObject, IReorderTarget
{
    private readonly IActiveListService _lists;
    private readonly IListCatalogActions _actions;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="actions">Creates, copies, renames and deletes lists, and links them with the catalogs.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="navigation">Opens a list's checklist.</param>
    public ListsPageViewModel(
        IActiveListService lists,
        IListCatalogActions actions,
        IDialogService dialogs,
        INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);

        _lists = lists;
        _actions = actions;
        _dialogs = dialogs;
        _navigation = navigation;

        NewListCommand = new AsyncRelayCommand(OnNewListAsync);
        NewListFromCatalogCommand = new AsyncRelayCommand(_actions.NewListFromCatalogAsync);
        ImportCommand = new AsyncRelayCommand(() => _actions.ImportAsync());
        RefreshCommand = new AsyncRelayCommand(() => _actions.RefreshAsync());

        _lists.EntriesChanged += (_, _) => Sync();
        _lists.Touched += (_, entry) => Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry))?.Refresh();

        Sync();
    }

    /// <summary>
    /// Gets one card per list, in the order the service keeps them.
    /// </summary>
    public ObservableCollection<ListCardViewModel> Cards { get; } = [];

    /// <summary>
    /// Gets a value indicating whether there is no list at all.
    /// </summary>
    public bool IsEmpty { get; private set => SetProperty(ref field, value); } = true;

    /// <summary>
    /// Gets the command that asks for a name, creates the list and opens it.
    /// </summary>
    public AsyncRelayCommand NewListCommand { get; }

    /// <summary>
    /// Gets the command that imports lists from files picked in the system picker — exported by
    /// Enigma.Tasks or by another phone.
    /// </summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <summary>
    /// Gets the command that builds a new list from the items picked in a catalog.
    /// </summary>
    public AsyncRelayCommand NewListFromCatalogCommand { get; }

    /// <summary>
    /// Gets the command that reads the lists again from the database.
    /// </summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <inheritdoc />
    public bool CanTake(object dragged) => dragged is ListCardViewModel;

    /// <inheritdoc />
    public bool Drop(object dragged, int slotIndex)
        => dragged is ListCardViewModel card && _lists.MoveToSlot(card.Entry, slotIndex);

    /// <summary>
    /// Opens a list's checklist.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once the checklist is shown.</returns>
    internal async Task OpenAsync(ListCardViewModel card)
    {
        _lists.Open(card.Entry);
        await _navigation.PushAsync(ShellPage.Checklist);
    }

    /// <summary>
    /// Asks for a new name and renames the list.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once the list is renamed, or the user cancelled.</returns>
    internal async Task RenameAsync(ListCardViewModel card)
    {
        string? name = await _dialogs.PromptAsync(
            Strings.RenameListTitle,
            card.Entry.List.Name,
            Strings.Rename,
            Strings.ListNamePlaceholder);

        if (name is not null)
        {
            await _actions.RenameAsync(card.Entry, name);
        }
    }

    /// <summary>
    /// Duplicates the list.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once the copy is written.</returns>
    internal Task DuplicateAsync(ListCardViewModel card) => _actions.DuplicateAsync(card.Entry);

    /// <summary>
    /// Exports the list as a JSON file, where the user picks.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once the file is written, or the user cancelled.</returns>
    internal Task SaveAsCatalogAsync(ListCardViewModel card) => _actions.SaveAsCatalogAsync(card.Entry);

    internal Task ExportAsync(ListCardViewModel card) => _actions.ExportAsync(card.Entry);

    /// <summary>
    /// Moves the list up or down by one.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    internal void Move(ListCardViewModel card, int delta) => _lists.Move(card.Entry, delta);

    /// <summary>
    /// Asks for somebody's name and shares a list with them.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once it is shared, refused or cancelled.</returns>
    internal async Task ShareAsync(ListCardViewModel card)
    {
        string? name = await _dialogs.PromptAsync(
            Format(Strings.ShareWith, card.Name),
            string.Empty,
            Strings.Share,
            Strings.SharePlaceholder);

        if (name is not null)
        {
            await _actions.ShareAsync(card.Entry, name);
            card.Refresh();
        }
    }

    /// <summary>
    /// Asks, then takes a list back from everybody it is shared with.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once nobody else has it, or the question was cancelled.</returns>
    internal async Task StopSharingAsync(ListCardViewModel card)
    {
        bool confirmed = await _dialogs.ConfirmAsync(
            Format(Strings.StopSharingTitle, card.Name),
            Format(Strings.StopSharingMessage, string.Join(", ", card.Entry.Sharing.Members)),
            Strings.StopSharing,
            destructive: true);

        if (confirmed)
        {
            await _actions.StopSharingAsync(card.Entry);
            card.Refresh();
        }
    }

    /// <summary>
    /// Asks, then deletes the list.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once the list is gone, or the user changed their mind.</returns>
    internal async Task DeleteAsync(ListCardViewModel card)
    {
        // The action is the same: the store only takes this person off somebody else's list.
        bool confirmed = card.IsOwner
            ? await _dialogs.ConfirmAsync(
                Format(Strings.DeleteListTitle, card.Name),
                Strings.DeleteListMessage,
                Strings.Delete,
                destructive: true)
            : await _dialogs.ConfirmAsync(
                Format(Strings.LeaveTitle, card.Name),
                Format(Strings.LeaveMessage, card.Entry.Sharing.OwnerName),
                Strings.Leave,
                destructive: true);

        if (confirmed)
        {
            await _actions.DeleteAsync(card.Entry);
        }
    }

    private async Task OnNewListAsync()
    {
        string? name = await _dialogs.PromptAsync(Strings.NewListTitle, null, Strings.Create, Strings.ListNamePlaceholder);

        if (name is null || await _actions.CreateAsync(name) is not { } entry)
        {
            return;
        }

        if (Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry)) is { } created)
        {
            await OpenAsync(created);
        }
    }

    /// <summary>
    /// Brings the cards in step with the service, keeping those still there: a card that moves must not take
    /// the whole page with it.
    /// </summary>
    private void Sync()
    {
        Cards.SyncWith(_lists.Entries, card => card.Entry, entry => new ListCardViewModel(entry, this), card => card.Refresh());

        IsEmpty = Cards.Count == 0;
    }

    private static string Format(string format, string argument)
        => string.Format(CultureInfo.CurrentCulture, format, argument);
}
