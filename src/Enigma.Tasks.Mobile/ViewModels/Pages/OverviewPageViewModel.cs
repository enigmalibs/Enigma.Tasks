using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs an overview page, the lists' or the catalogs': one card each, the empty state, and what the page and
/// each card can do.
/// </summary>
/// <remarks>
/// A singleton that lives as long as the application, so its subscriptions to the service are never detached.
/// </remarks>
public abstract class OverviewPageViewModel : ObservableObject, IReorderTarget
{
    private readonly IActiveListService _entries;
    private readonly IListActions _actions;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entries">The lists or the catalogs, and which one is open.</param>
    /// <param name="actions">Creates, copies, renames, deletes, shares, exports and imports them.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="navigation">Opens the page of one of them.</param>
    protected OverviewPageViewModel(
        IActiveListService entries,
        IListActions actions,
        IDialogService dialogs,
        INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);

        _entries = entries;
        _actions = actions;
        _dialogs = dialogs;
        _navigation = navigation;

        NewCommand = new AsyncRelayCommand(OnNewAsync);
        ImportCommand = new AsyncRelayCommand(() => _actions.ImportAsync());
        RefreshCommand = new AsyncRelayCommand(() => _actions.RefreshAsync());

        _entries.EntriesChanged += (_, _) => Sync();
        _entries.Touched += (_, entry) => Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry))?.Refresh();
    }

    /// <summary>
    /// Gets one card per list or catalog, in the order the service keeps them.
    /// </summary>
    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>
    /// Gets the page's header.
    /// </summary>
    public abstract string Title { get; }

    /// <summary>
    /// Gets the icon of the empty state.
    /// </summary>
    public abstract PhosphorIcon Icon { get; }

    /// <summary>
    /// Gets what the empty state says.
    /// </summary>
    public abstract string EmptyTitle { get; }

    /// <summary>
    /// Gets what the empty state explains.
    /// </summary>
    public abstract string EmptyHint { get; }

    /// <summary>
    /// Gets what the button that creates one is called, and the dialog that names it.
    /// </summary>
    public abstract string NewLabel { get; }

    /// <summary>
    /// Gets what the import button is called.
    /// </summary>
    public abstract string ImportLabel { get; }

    /// <summary>
    /// Gets a value indicating whether there is nothing to show, which shows the empty state.
    /// </summary>
    public bool IsEmpty { get; private set => SetProperty(ref field, value); } = true;

    /// <summary>
    /// Gets the command that asks for a name, creates an empty one and opens it.
    /// </summary>
    public AsyncRelayCommand NewCommand { get; }

    /// <summary>
    /// Gets the command that builds a new list from the items picked in a catalog; <see langword="null"/> for
    /// the catalogs, which start from nothing.
    /// </summary>
    public virtual AsyncRelayCommand? NewListFromCatalogCommand => null;

    /// <summary>
    /// Gets the command that imports the files picked in the system picker, exported by Enigma.Tasks or by
    /// another phone.
    /// </summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <summary>
    /// Gets the command that reads everything again from the database, as somebody else may have left it.
    /// </summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Gets what the dialog that renames one is called.
    /// </summary>
    protected abstract string RenameTitle { get; }

    /// <summary>
    /// Gets what the empty box of those two dialogs says.
    /// </summary>
    protected abstract string NamePlaceholder { get; }

    /// <summary>
    /// Gets what is lost by deleting one, for whoever has to confirm it.
    /// </summary>
    protected abstract string DeleteMessage { get; }

    /// <summary>
    /// Gets the page that shows the one that is opened.
    /// </summary>
    protected abstract ShellPage OpenedPage { get; }

    /// <inheritdoc />
    public bool CanTake(object dragged) => dragged is CardViewModel card && Cards.Contains(card);

    /// <inheritdoc />
    public bool Drop(object dragged, int slotIndex)
        => dragged is CardViewModel card && _entries.MoveToSlot(card.Entry, slotIndex);

    /// <summary>
    /// Opens the page of a card.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once the page is shown.</returns>
    internal async Task OpenAsync(CardViewModel card)
    {
        _entries.Open(card.Entry);
        await _navigation.PushAsync(OpenedPage);
    }

    /// <summary>
    /// Asks for a new name and gives it.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once it is renamed, or the user cancelled.</returns>
    internal async Task RenameAsync(CardViewModel card)
    {
        string? name = await _dialogs.PromptAsync(RenameTitle, card.Entry.List.Name, Strings.Rename, NamePlaceholder);

        if (name is not null)
        {
            await _actions.RenameAsync(card.Entry, name);
        }
    }

    /// <summary>
    /// Makes a copy.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once the copy is written.</returns>
    internal Task DuplicateAsync(CardViewModel card) => _actions.DuplicateAsync(card.Entry);

    /// <summary>
    /// Exports as a JSON file, where the user picks.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once the file is written, or the user cancelled.</returns>
    internal Task ExportAsync(CardViewModel card) => _actions.ExportAsync(card.Entry);

    /// <summary>
    /// Moves a card up or down by one.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    internal void Move(CardViewModel card, int delta) => _entries.Move(card.Entry, delta);

    /// <summary>
    /// Asks for somebody's name and shares with them.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once it is shared, refused or cancelled.</returns>
    internal async Task ShareAsync(CardViewModel card)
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
    /// Asks, then takes it back from everybody it is shared with.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once nobody else has it, or the question was cancelled.</returns>
    internal async Task StopSharingAsync(CardViewModel card)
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
    /// Asks, then deletes.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>A task that completes once it is gone, or the user changed their mind.</returns>
    internal async Task DeleteAsync(CardViewModel card)
    {
        // The action is the same: the store only takes this person off what is somebody else's.
        bool confirmed = card.IsOwner
            ? await _dialogs.ConfirmAsync(
                Format(Strings.DeleteTitle, card.Name),
                DeleteMessage,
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

    /// <summary>
    /// Builds the card of a new entry.
    /// </summary>
    /// <param name="entry">The list or the catalog.</param>
    /// <returns>Its card.</returns>
    protected abstract CardViewModel CreateCard(WorkspaceEntry entry);

    /// <summary>
    /// Brings the cards in step with the service, keeping those still there: a card that moves must not take
    /// the whole page with it. A subclass calls it at the end of its constructor.
    /// </summary>
    protected void Sync()
    {
        Cards.SyncWith(_entries.Entries, card => card.Entry, CreateCard, card => card.Refresh());

        IsEmpty = Cards.Count == 0;
    }

    private async Task OnNewAsync()
    {
        string? name = await _dialogs.PromptAsync(NewLabel, null, Strings.Create, NamePlaceholder);

        if (name is null || await _actions.CreateAsync(name) is not { } entry)
        {
            return;
        }

        if (Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry)) is { } created)
        {
            await OpenAsync(created);
        }
    }

    private static string Format(string format, string argument)
        => string.Format(CultureInfo.CurrentCulture, format, argument);
}
