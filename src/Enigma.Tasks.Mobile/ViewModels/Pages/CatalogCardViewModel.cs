using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One catalog's card on the Catalogs page: its name, how many items it holds, and its menu.
/// </summary>
public sealed class CatalogCardViewModel : ObservableObject
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The catalog this card shows.</param>
    /// <param name="page">The page whose commands the card's buttons run.</param>
    public CatalogCardViewModel(WorkspaceEntry entry, CatalogsPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(page);

        Entry = entry;
        OpenCommand = new AsyncRelayCommand(() => page.OpenAsync(this));
        RenameCommand = new AsyncRelayCommand(() => page.RenameAsync(this));
        DuplicateCommand = new AsyncRelayCommand(() => page.DuplicateAsync(this));
        ExportCommand = new AsyncRelayCommand(() => page.ExportAsync(this));
        DeleteCommand = new AsyncRelayCommand(() => page.DeleteAsync(this));

        Refresh();
    }

    /// <summary>
    /// Gets the catalog this card shows.
    /// </summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>
    /// Gets the catalog's name.
    /// </summary>
    public string Name
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ActionsLabel));
            }
        }
    } = string.Empty;

    /// <summary>
    /// Gets how many items the catalog holds, in words: "1 item", "84 items".
    /// </summary>
    public string ItemCountText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the accessible name of the card's menu button.
    /// </summary>
    public string ActionsLabel => string.Format(CultureInfo.CurrentCulture, Strings.CatalogActionsFor, Name);

    /// <summary>
    /// Gets the command that opens the catalog editor.
    /// </summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>
    /// Gets the command that renames the catalog.
    /// </summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>
    /// Gets the command that copies the catalog.
    /// </summary>
    public AsyncRelayCommand DuplicateCommand { get; }

    /// <summary>
    /// Gets the command that exports the catalog as a list file.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// Gets the command that deletes the catalog, once confirmed.
    /// </summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Re-reads the name and the item count from the catalog.
    /// </summary>
    public void Refresh()
    {
        Name = Entry.List.Name;
        ItemCountText = FormatItemCount(Entry.List);
    }

    /// <summary>
    /// Says how many items a catalog holds: "1 item", "84 items".
    /// </summary>
    /// <param name="catalog">The catalog.</param>
    /// <returns>The count, in words.</returns>
    internal static string FormatItemCount(TaskList catalog)
    {
        int items = ListProgress.Of(catalog).Total;

        return items == 1
            ? Strings.OneItem
            : string.Format(CultureInfo.CurrentCulture, Strings.ManyItems, items);
    }
}
