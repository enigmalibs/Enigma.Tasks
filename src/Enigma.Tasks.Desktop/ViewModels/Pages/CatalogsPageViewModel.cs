using System;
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
/// The catalogs: a card each and, once one is opened, that catalog's editor in their place.
/// </summary>
public sealed class CatalogsPageViewModel : PageViewModelBase
{
    private readonly IActiveCatalogService _catalogs;
    private readonly ICatalogActions _actions;
    private readonly IContentDialogService _dialogs;
    private readonly IPickSession _picking;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">The catalogs the application knows about.</param>
    /// <param name="actions">Everything that adds, changes or removes one.</param>
    /// <param name="dialogs">Asks the user to confirm or to name.</param>
    /// <param name="editor">The open catalog.</param>
    /// <param name="picking">Starts a list from a catalog.</param>
    public CatalogsPageViewModel(
        IActiveCatalogService catalogs,
        ICatalogActions actions,
        IContentDialogService dialogs,
        CatalogEditorViewModel editor,
        IPickSession picking)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(picking);

        _catalogs = catalogs;
        _actions = actions;
        _dialogs = dialogs;
        _picking = picking;
        Editor = editor;

        NewCatalogCommand = new AsyncRelayCommand(() => _actions.CreateAsync(Strings.NewCatalogName));
        ImportFileCommand = new AsyncRelayCommand(() => _actions.ImportFromFileAsync());
        RefreshCommand = new AsyncRelayCommand(() => _actions.RefreshAsync());

        _catalogs.EntriesChanged += (_, _) => Rebuild();

        // Coming back from the editor, the open catalog's card may have a new composition.
        _catalogs.CurrentChanged += (_, _) => Rebuild();

        Rebuild();
    }

    /// <summary>Gets one card per catalog, by name.</summary>
    public ObservableCollection<CatalogCardViewModel> Cards { get; } = [];

    /// <summary>Gets the open catalog's editor.</summary>
    public CatalogEditorViewModel Editor { get; }

    /// <summary>Gets a value indicating whether a catalog is open.</summary>
    public bool IsOpen => _catalogs.Current is not null;

    /// <summary>Gets a value indicating whether the page shows the cards.</summary>
    public bool IsBrowsing => !IsOpen;

    /// <summary>Gets a value indicating whether there is no catalog at all.</summary>
    public bool IsEmpty => Cards.Count == 0;

    /// <summary>Gets a value indicating whether there is a card to show.</summary>
    public bool IsNotEmpty => !IsEmpty;

    /// <summary>Gets the command that creates a catalog and opens it.</summary>
    public AsyncRelayCommand NewCatalogCommand { get; }

    /// <summary>Gets the command that imports a list file as a catalog.</summary>
    public AsyncRelayCommand ImportFileCommand { get; }

    /// <summary>Gets the command that reads the catalogs again, as somebody else may have left them.</summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>
    /// Opens a catalog in the editor.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the catalog is open.</returns>
    public Task OpenAsync(CatalogCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        return _catalogs.OpenAsync(card.Entry);
    }

    /// <summary>
    /// Picks a new list's items in a catalog.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    public void StartList(CatalogCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        _picking.StartNewList(ShellPage.Catalogs, card.Entry);
    }

    /// <summary>
    /// Copies a catalog.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the copy is stored.</returns>
    public Task DuplicateAsync(CatalogCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        return _actions.DuplicateAsync(card.Entry);
    }

    /// <summary>
    /// Asks for a new name and renames a catalog.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the catalog has been renamed.</returns>
    public async Task RenameAsync(CatalogCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        string? name = await Dialogs.PromptAsync(_dialogs, Strings.RenameCatalog, card.Entry.List.Name);

        if (!string.IsNullOrWhiteSpace(name))
        {
            await _actions.RenameAsync(card.Entry, name);
        }
    }

    /// <summary>
    /// Writes a catalog out to a file of the user's choosing.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <param name="format">Which format to write.</param>
    /// <returns>A task that completes once the file is written or the dialog dismissed.</returns>
    public Task ExportAsync(CatalogCardViewModel card, ListFormat format)
    {
        ArgumentNullException.ThrowIfNull(card);

        return _actions.ExportAsync(card.Entry, format);
    }

    /// <summary>
    /// Asks for somebody's name and shares a catalog with them.
    /// </summary>
    /// <param name="card">The catalog's card.</param>
    /// <returns>A task that completes once it is shared, refused or cancelled.</returns>
    public async Task ShareAsync(CatalogCardViewModel card)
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
    /// Asks, then takes a catalog back from everybody it is shared with.
    /// </summary>
    /// <param name="card">The catalog's card.</param>
    /// <returns>A task that completes once nobody else has it, or the question was dismissed.</returns>
    public async Task StopSharingAsync(CatalogCardViewModel card)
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
    /// Asks for confirmation and deletes a catalog, or leaves it when it is somebody else's.
    /// </summary>
    /// <param name="card">The card that was clicked.</param>
    /// <returns>A task that completes once the catalog is gone, or the dialog dismissed.</returns>
    public async Task DeleteAsync(CatalogCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        // The action is the same: the store only takes this person off somebody else's catalog.
        bool confirmed = card.IsOwner
            ? await Dialogs.ConfirmAsync(
                _dialogs,
                Strings.ConfirmDeleteCatalogTitle,
                Messages.ConfirmDeleteCatalog(card.Entry.List.Name, ListProgress.Of(card.Entry.List).Total),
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

    private void Rebuild()
    {
        Cards.Clear();

        foreach (WorkspaceEntry entry in _catalogs.Entries)
        {
            Cards.Add(new CatalogCardViewModel(entry, this));
        }

        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(IsBrowsing));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsNotEmpty));
    }
}
