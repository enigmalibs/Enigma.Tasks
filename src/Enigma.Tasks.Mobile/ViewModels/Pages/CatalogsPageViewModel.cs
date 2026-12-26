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
/// The Catalogs page: one card per catalog, the empty state, and what the page and each card can do.
/// </summary>
public sealed class CatalogsPageViewModel : ObservableObject, IReorderTarget
{
    private readonly IActiveCatalogService _catalogs;
    private readonly ICatalogActions _actions;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">The catalogs, and which one is open.</param>
    /// <param name="actions">Creates, copies, renames, deletes, exports and imports catalogs.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="navigation">Opens the catalog editor.</param>
    public CatalogsPageViewModel(
        IActiveCatalogService catalogs,
        ICatalogActions actions,
        IDialogService dialogs,
        INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);

        _catalogs = catalogs;
        _actions = actions;
        _dialogs = dialogs;
        _navigation = navigation;

        NewCatalogCommand = new AsyncRelayCommand(OnNewCatalogAsync);
        ImportCommand = new AsyncRelayCommand(() => _actions.ImportAsync());
        RefreshCommand = new AsyncRelayCommand(() => _actions.RefreshAsync());

        _catalogs.EntriesChanged += (_, _) => Sync();
        _catalogs.Touched += (_, entry) => Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry))?.Refresh();

        Sync();
    }

    /// <summary>
    /// Gets one card per catalog, in the order the service keeps them.
    /// </summary>
    public ObservableCollection<CatalogCardViewModel> Cards { get; } = [];

    /// <summary>
    /// Gets whether there is no catalog at all, which shows the empty state.
    /// </summary>
    public bool IsEmpty { get; private set => SetProperty(ref field, value); } = true;

    /// <summary>
    /// Gets the command that names a new catalog, creates it and opens it.
    /// </summary>
    public AsyncRelayCommand NewCatalogCommand { get; }

    /// <summary>
    /// Gets the command that imports list files as catalogs.
    /// </summary>
    public AsyncRelayCommand ImportCommand { get; }

    /// <summary>
    /// Gets the command that reads the catalogs again, as somebody else may have left them.
    /// </summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <inheritdoc />
    public bool CanTake(object dragged) => dragged is CatalogCardViewModel;

    /// <inheritdoc />
    public bool Drop(object dragged, int slotIndex)
        => dragged is CatalogCardViewModel card && _catalogs.MoveToSlot(card.Entry, slotIndex);

    internal async Task OpenAsync(CatalogCardViewModel card)
    {
        _catalogs.Open(card.Entry);
        await _navigation.PushAsync(ShellPage.Catalog);
    }

    internal async Task RenameAsync(CatalogCardViewModel card)
    {
        string? name = await _dialogs.PromptAsync(
            Strings.RenameCatalogTitle,
            card.Entry.List.Name,
            Strings.Rename,
            Strings.CatalogNamePlaceholder);

        if (name is not null)
        {
            await _actions.RenameAsync(card.Entry, name);
        }
    }

    internal Task DuplicateAsync(CatalogCardViewModel card) => _actions.DuplicateAsync(card.Entry);

    internal Task ExportAsync(CatalogCardViewModel card) => _actions.ExportAsync(card.Entry);

    /// <summary>
    /// Moves the catalog up or down by one.
    /// </summary>
    /// <param name="card">The catalog's card.</param>
    /// <param name="delta">-1 for up, 1 for down.</param>
    internal void Move(CatalogCardViewModel card, int delta) => _catalogs.Move(card.Entry, delta);

    /// <summary>
    /// Asks for somebody's name and shares the catalog with them.
    /// </summary>
    /// <param name="card">The catalog's card.</param>
    /// <returns>A task that completes once it is shared, refused or cancelled.</returns>
    internal async Task ShareAsync(CatalogCardViewModel card)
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
    /// Asks, then takes a catalog back from everybody it is shared with.
    /// </summary>
    /// <param name="card">The catalog's card.</param>
    /// <returns>A task that completes once nobody else has it, or the question was cancelled.</returns>
    internal async Task StopSharingAsync(CatalogCardViewModel card)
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

    internal async Task DeleteAsync(CatalogCardViewModel card)
    {
        // The action is the same: the store only takes this person off somebody else's catalog.
        bool confirmed = card.IsOwner
            ? await _dialogs.ConfirmAsync(
                Format(Strings.DeleteCatalogTitle, card.Name),
                Strings.DeleteCatalogMessage,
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

    private async Task OnNewCatalogAsync()
    {
        string? name = await _dialogs.PromptAsync(Strings.NewCatalogTitle, null, Strings.Create, Strings.CatalogNamePlaceholder);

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
        Cards.SyncWith(_catalogs.Entries, card => card.Entry, entry => new CatalogCardViewModel(entry, this), card => card.Refresh());

        IsEmpty = Cards.Count == 0;
    }

    private static string Format(string format, string argument)
        => string.Format(CultureInfo.CurrentCulture, format, argument);
}
