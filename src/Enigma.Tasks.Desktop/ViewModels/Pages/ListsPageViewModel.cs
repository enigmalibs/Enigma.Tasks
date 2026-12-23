using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The library: every list there is, and everything that reads or writes a file.
/// </summary>
/// <remarks>
/// This page is the answer to the reason this application exists. In a browser, getting a list in
/// or out means a download folder and a file input; here it means the system's own open and save
/// dialogs, and files you can drop on the window.
/// </remarks>
public sealed class ListsPageViewModel : PageViewModelBase
{
    private readonly IActiveListService _lists;
    private readonly IListActions _actions;
    private readonly IContentDialogService _dialogs;
    private readonly IShellNavigation _shell;
    private readonly IPickSession _picking;
    private readonly ICatalogActions _catalogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="actions">Everything that changes the workspace.</param>
    /// <param name="dialogs">Asks the user to confirm, to name, or to paste.</param>
    /// <param name="shell">Used to go to the list once one is open.</param>
    /// <param name="picking">Starts a list from a catalog.</param>
    /// <param name="catalogs">Saves a list as a catalog.</param>
    public ListsPageViewModel(
        IActiveListService lists,
        IListActions actions,
        IContentDialogService dialogs,
        IShellNavigation shell,
        IPickSession picking,
        ICatalogActions catalogs)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(picking);
        ArgumentNullException.ThrowIfNull(catalogs);

        _lists = lists;
        _actions = actions;
        _dialogs = dialogs;
        _shell = shell;
        _picking = picking;
        _catalogs = catalogs;

        NewListCommand = new AsyncRelayCommand(OnNewListAsync);
        NewListFromCatalogCommand = new RelayCommand(() => _picking.StartNewList(ShellPage.Lists));
        ImportFileCommand = new AsyncRelayCommand(OnImportFileAsync);
        PasteListCommand = new AsyncRelayCommand(OnPasteListAsync);
        RefreshCommand = new AsyncRelayCommand(OnRefreshAsync);

        _lists.EntriesChanged += (_, _) => Rebuild();
        _lists.CurrentChanged += (_, _) => RefreshCards();

        Rebuild();
    }

    /// <summary>
    /// Gets one card per list, in the order the workspace hands them over.
    /// </summary>
    public ObservableCollection<ListCardViewModel> Cards { get; } = [];

    /// <summary>
    /// Gets a value indicating whether the workspace holds no list at all.
    /// </summary>
    public bool IsEmpty => Cards.Count == 0;

    /// <summary>
    /// Gets a value indicating whether there is anything to show.
    /// </summary>
    public bool IsNotEmpty => !IsEmpty;

    /// <summary>
    /// Gets the list currently open, which is the one the cards highlight.
    /// </summary>
    public WorkspaceEntry? Current => _lists.Current;

    /// <summary>Gets the command that creates a list.</summary>
    public AsyncRelayCommand NewListCommand { get; }

    /// <summary>Gets the command that picks a new list's items in a catalog.</summary>
    public RelayCommand NewListFromCatalogCommand { get; }

    /// <summary>Gets the command that imports a file.</summary>
    public AsyncRelayCommand ImportFileCommand { get; }

    /// <summary>Gets the command that imports pasted text.</summary>
    public AsyncRelayCommand PasteListCommand { get; }

    /// <summary>Gets the command that reads the lists and the catalogs again.</summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Opens a list and shows it.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the list is open.</returns>
    public async Task OpenAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        await _lists.OpenAsync(card.Entry);
        _shell.GoTo(ShellPage.Checklist);
    }

    /// <summary>
    /// Copies a list.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the copy is stored.</returns>
    public async Task DuplicateAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        await _actions.DuplicateAsync(card.Entry);
    }

    /// <summary>
    /// Copies a list into a new catalog.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the catalog is stored.</returns>
    public async Task SaveAsCatalogAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        await _catalogs.SaveAsCatalogAsync(card.Entry);
    }

    /// <summary>
    /// Asks for a new name and renames a list.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the list has been renamed.</returns>
    public async Task RenameAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        string? name = await Dialogs.PromptAsync(_dialogs, Strings.RenameListTitle, card.Entry.List.Name);

        if (!string.IsNullOrWhiteSpace(name))
        {
            await _actions.RenameAsync(card.Entry, name);
        }
    }

    /// <summary>
    /// Writes a list out to a file of the user's choosing.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="format">Which format to write.</param>
    /// <returns>A task that completes once the file is written or the dialog dismissed.</returns>
    public async Task ExportAsync(ListCardViewModel card, ListFormat format)
    {
        ArgumentNullException.ThrowIfNull(card);

        await _actions.ExportAsync(card.Entry, format);
    }

    /// <summary>
    /// Asks for somebody's name and shares a list with them.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once it is shared, refused or cancelled.</returns>
    public async Task ShareAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        string? name = await Dialogs.PromptAsync(_dialogs, Messages.ShareWith(card.Name), null, Strings.Share);

        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        await _actions.ShareAsync(card.Entry, name.Trim());
        card.Refresh();
    }

    /// <summary>
    /// Asks, then takes a list back from everybody it is shared with.
    /// </summary>
    /// <param name="card">The list's card.</param>
    /// <returns>A task that completes once nobody else has it, or the question was dismissed.</returns>
    public async Task StopSharingAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        bool confirmed = await Dialogs.ConfirmAsync(
            _dialogs,
            Messages.StopSharingTitle(card.Name),
            Messages.StopSharingMessage(card.Entry.Sharing.Members),
            Strings.StopSharing);

        if (confirmed)
        {
            await _actions.StopSharingAsync(card.Entry);
            card.Refresh();
        }
    }

    /// <summary>
    /// Asks for confirmation and deletes a list.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the list is gone, or the dialog dismissed.</returns>
    public async Task DeleteAsync(ListCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        int items = ListProgress.Of(card.Entry.List).Total;

        // The action is the same: the store only takes this person off somebody else's list.
        bool confirmed = card.IsOwner
            ? await Dialogs.ConfirmAsync(
                _dialogs,
                Strings.ConfirmDeleteListTitle,
                Messages.ConfirmDeleteList(card.Entry.List.Name, items),
                Strings.ConfirmDelete)
            : await Dialogs.ConfirmAsync(
                _dialogs,
                Messages.LeaveTitle(card.Name),
                Messages.LeaveMessage(card.Entry.Sharing.OwnerName),
                Strings.Leave);

        if (confirmed)
        {
            await _actions.DeleteAsync(card.Entry);
        }
    }

    private async Task OnRefreshAsync()
    {
        // One database: when the lists cannot be read, the catalogs would only say it a second time.
        if (await _actions.RefreshAsync())
        {
            await _catalogs.RefreshAsync();
        }
    }

    private async Task OnNewListAsync()
    {
        if (await _actions.CreateAsync(Strings.NewListName) is not null)
        {
            _shell.GoTo(ShellPage.Checklist);
        }
    }

    private async Task OnImportFileAsync()
    {
        if (await _actions.ImportFromFileAsync() is not null)
        {
            _shell.GoTo(ShellPage.Checklist);
        }
    }

    private async Task OnPasteListAsync()
    {
        string? text = await Dialogs.PromptTextAsync(
            _dialogs,
            Strings.PasteTitle,
            Strings.PasteHint,
            Strings.PastePlaceholder,
            Strings.Import);

        if (!string.IsNullOrWhiteSpace(text) && await _actions.ImportTextAsync(text) is not null)
        {
            _shell.GoTo(ShellPage.Checklist);
        }
    }

    private void Rebuild()
    {
        Cards.Clear();

        foreach (WorkspaceEntry entry in _lists.Entries)
        {
            Cards.Add(new ListCardViewModel(entry, this));
        }

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsNotEmpty));
    }

    private void RefreshCards()
    {
        OnPropertyChanged(nameof(Current));

        foreach (ListCardViewModel card in Cards)
        {
            card.Refresh();
        }
    }
}
