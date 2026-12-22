using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// The Catalogs page: one card per catalog, the empty state, and what the page and each card can do.
/// </summary>
public sealed class CatalogsPageViewModel : ObservableObject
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

        _catalogs.EntriesChanged += (_, _) => Rebuild();
        _catalogs.Touched += (_, entry) => Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry))?.Refresh();

        Rebuild();
    }

    /// <summary>
    /// Gets one card per catalog, ordered by name.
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

    internal async Task DeleteAsync(CatalogCardViewModel card)
    {
        bool confirmed = await _dialogs.ConfirmAsync(
            string.Format(CultureInfo.CurrentCulture, Strings.DeleteCatalogTitle, card.Entry.List.Name),
            Strings.DeleteCatalogMessage,
            Strings.Delete,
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

    private void Rebuild()
    {
        Cards.Clear();

        foreach (WorkspaceEntry entry in _catalogs.Entries)
        {
            Cards.Add(new CatalogCardViewModel(entry, this));
        }

        IsEmpty = Cards.Count == 0;
    }
}
