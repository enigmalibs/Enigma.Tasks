using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// Backs an overview page, the lists' or the catalogs': one card each, the empty state, and what the page and
/// each card can do.
/// </summary>
public abstract class OverviewPageViewModel : PageViewModelBase
{
    private readonly IKnownLists _entries;
    private readonly IListActions _actions;
    private readonly IContentDialogService _dialogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">The lists or the catalogs, and what can be done to them.</param>
    /// <param name="dialogs">Asks the user to confirm or to name.</param>
    protected OverviewPageViewModel(ListTools tools, IContentDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(dialogs);

        _entries = tools.Entries;
        _actions = tools.Actions;
        _dialogs = dialogs;

        NewCommand = new AsyncRelayCommand(OnNewAsync);
        ImportFileCommand = new AsyncRelayCommand(OnImportFileAsync);
        RefreshCommand = new AsyncRelayCommand(RefreshUntilLeftAsync);

        _entries.EntriesChanged += (_, _) => Rebuild();
        _entries.CurrentChanged += (_, _) => RefreshCards();
    }

    /// <summary>
    /// Gets one card per list or catalog, in the order the workspace hands them over.
    /// </summary>
    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Gets the page's heading.</summary>
    public abstract string Title { get; }

    /// <summary>Gets the icon of the empty state.</summary>
    public abstract PhosphorIcon Icon { get; }

    /// <summary>Gets what the empty state says.</summary>
    public abstract string EmptyTitle { get; }

    /// <summary>Gets what the empty state explains.</summary>
    public abstract string EmptyHint { get; }

    /// <summary>Gets what the button that creates one is called.</summary>
    public abstract string NewLabel { get; }

    /// <summary>Gets a value indicating whether there is nothing to show, which shows the empty state.</summary>
    public bool IsEmpty => Cards.Count == 0;

    /// <summary>Gets a value indicating whether there is a card to show.</summary>
    public bool IsNotEmpty => !IsEmpty;

    /// <summary>Gets the one currently open, which is the one the cards highlight.</summary>
    public WorkspaceEntry? Current => _entries.Current;

    /// <summary>Gets the command that creates one and opens it.</summary>
    public AsyncRelayCommand NewCommand { get; }

    /// <summary>
    /// Gets the command that picks a new list's items in a catalog; <see langword="null"/> for the catalogs,
    /// whose cards each have it.
    /// </summary>
    public virtual RelayCommand? NewListFromCatalogCommand => null;

    /// <summary>
    /// Gets the command that imports pasted text; <see langword="null"/> where there is no such thing.
    /// </summary>
    public virtual AsyncRelayCommand? PasteListCommand => null;

    /// <summary>Gets the command that imports a file.</summary>
    public AsyncRelayCommand ImportFileCommand { get; }

    /// <summary>Gets the command that reads everything again, as somebody else may have left it.</summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>Gets what the dialog that renames one is called.</summary>
    protected abstract string RenameTitle { get; }

    /// <summary>Gets what the dialog that confirms a deletion is called.</summary>
    protected abstract string DeleteTitle { get; }

    /// <inheritdoc />
    /// <remarks>
    /// What is still being read was for this page. What is being written goes on: it was asked for, and must not
    /// be left half done.
    /// </remarks>
    public override Task<bool> OnDisappearingAsync()
    {
        RefreshCommand.Cancel();

        return base.OnDisappearingAsync();
    }

    /// <summary>
    /// Opens the one a card stands for, and shows it.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    internal void Open(CardViewModel card)
    {
        _entries.Open(card.Entry);
        OnOpened();
    }

    /// <summary>
    /// Makes a copy.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once the copy is stored.</returns>
    internal Task DuplicateAsync(CardViewModel card, CancellationToken cancellationToken = default)
        => _actions.DuplicateAsync(card.Entry, cancellationToken);

    /// <summary>
    /// Asks for a new name and gives it.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once it is renamed, or the dialog dismissed.</returns>
    internal async Task RenameAsync(CardViewModel card, CancellationToken cancellationToken = default)
    {
        string? name = await Dialogs.PromptAsync(_dialogs, RenameTitle, card.Entry.List.Name, null, cancellationToken);

        if (!string.IsNullOrWhiteSpace(name))
        {
            await _actions.RenameAsync(card.Entry, name, cancellationToken);
        }
    }

    /// <summary>
    /// Writes it out to a file of the user's choosing.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="format">Which format to write.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once the file is written or the dialog dismissed.</returns>
    internal Task ExportAsync(CardViewModel card, ListFormat format, CancellationToken cancellationToken = default)
        => _actions.ExportAsync(card.Entry, format, cancellationToken);

    /// <summary>
    /// Asks for somebody's name and shares with them.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once it is shared, refused or cancelled.</returns>
    internal async Task ShareAsync(CardViewModel card, CancellationToken cancellationToken = default)
    {
        string? name = await Dialogs.PromptAsync(_dialogs, Messages.ShareWith(card.Name), null, Strings.Share, cancellationToken);

        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        await _actions.ShareAsync(card.Entry, name.Trim(), cancellationToken);
        card.Refresh();
    }

    /// <summary>
    /// Asks, then takes it back from everybody it is shared with.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once nobody else has it, or the question was dismissed.</returns>
    internal async Task StopSharingAsync(CardViewModel card, CancellationToken cancellationToken = default)
    {
        bool confirmed = await Dialogs.ConfirmAsync(
            _dialogs,
            Messages.StopSharingTitle(card.Name),
            Messages.StopSharingMessage(card.Entry.Sharing.Members),
            Strings.StopSharing,
            cancellationToken);

        if (confirmed)
        {
            await _actions.StopSharingAsync(card.Entry, cancellationToken);
            card.Refresh();
        }
    }

    /// <summary>
    /// Asks for confirmation and deletes it, or leaves it when it is somebody else's.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once it is gone, or the dialog dismissed.</returns>
    internal async Task DeleteAsync(CardViewModel card, CancellationToken cancellationToken = default)
    {
        // The action is the same: the store only takes this person off what is somebody else's.
        bool confirmed = card.IsOwner
            ? await Dialogs.ConfirmAsync(
                _dialogs,
                DeleteTitle,
                DeleteMessage(card.Name, ListProgress.Of(card.Entry.List).Total),
                Strings.ConfirmDelete,
                cancellationToken)
            : await Dialogs.ConfirmAsync(
                _dialogs,
                Messages.LeaveTitle(card.Name),
                Messages.LeaveMessage(card.Entry.Sharing.OwnerName),
                Strings.Leave,
                cancellationToken);

        if (confirmed)
        {
            await _actions.DeleteAsync(card.Entry, cancellationToken);
        }
    }

    /// <summary>
    /// Says what a deletion takes away, for whoever has to confirm it.
    /// </summary>
    /// <param name="name">What it is called.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The question.</returns>
    protected abstract string DeleteMessage(string name, int items);

    /// <summary>
    /// Builds the card of an entry.
    /// </summary>
    /// <param name="entry">The list or the catalog.</param>
    /// <returns>Its card.</returns>
    protected abstract CardViewModel CreateCard(WorkspaceEntry entry);

    /// <summary>
    /// Creates one, named and opened by the action.
    /// </summary>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once it is there, or refused.</returns>
    protected abstract Task OnNewAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Imports a file of the user's choosing.
    /// </summary>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once it is imported, or the dialog dismissed.</returns>
    protected virtual Task OnImportFileAsync(CancellationToken cancellationToken) => _actions.ImportFromFileAsync(cancellationToken);

    /// <summary>
    /// Reads everything again.
    /// </summary>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>A task that completes once the page shows what is stored now.</returns>
    protected virtual Task OnRefreshAsync(CancellationToken cancellationToken) => _actions.RefreshAsync(cancellationToken);

    private async Task RefreshUntilLeftAsync(CancellationToken cancellationToken)
    {
        try
        {
            await OnRefreshAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page was left: what it shows is as it was, and there is nothing to say.
        }
    }

    /// <summary>
    /// Runs once a card was opened, for a page that shows the open one somewhere else.
    /// </summary>
    protected virtual void OnOpened()
    {
    }

    /// <summary>
    /// Shows a card per entry, from scratch. A subclass calls it at the end of its constructor.
    /// </summary>
    protected void Rebuild()
    {
        Cards.Clear();

        foreach (WorkspaceEntry entry in _entries.Entries)
        {
            Cards.Add(CreateCard(entry));
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsNotEmpty));
    }

    /// <summary>
    /// Runs when another one is opened, or none any more: the highlight moves, and the one that was open may
    /// hold something else than when its card was built.
    /// </summary>
    protected virtual void RefreshCards()
    {
        OnPropertyChanged(nameof(Current));

        foreach (CardViewModel card in Cards)
        {
            card.Refresh();
        }
    }
}
