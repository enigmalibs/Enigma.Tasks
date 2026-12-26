using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;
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
        ShareCommand = new AsyncRelayCommand(() => page.ShareAsync(this));
        StopSharingCommand = new AsyncRelayCommand(() => page.StopSharingAsync(this));
        ExportCommand = new AsyncRelayCommand(() => page.ExportAsync(this));
        MoveUpCommand = new RelayCommand(() => page.Move(this, -1));
        MoveDownCommand = new RelayCommand(() => page.Move(this, 1));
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
    public string ItemCountText => FormatItemCount(Entry.List);

    /// <summary>
    /// Gets a value indicating whether the catalog is one's own, rather than shared by somebody else.
    /// </summary>
    public bool IsOwner
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(DeleteLabel));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether there is anybody to take the catalog back from.
    /// </summary>
    public bool CanStopSharing { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets who else has the catalog, or who shared it; empty for a catalog nobody else has.
    /// </summary>
    public string SharingText => ListCardViewModel.FormatSharing(Entry.Sharing);

    /// <summary>
    /// Gets a value indicating whether <see cref="SharingText"/> says anything.
    /// </summary>
    public bool HasSharingText { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets what removing the catalog is called: somebody else's is only left.
    /// </summary>
    public string DeleteLabel => IsOwner ? Strings.Delete : Strings.Leave;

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
    /// Gets the command that shares the catalog with somebody.
    /// </summary>
    public AsyncRelayCommand ShareCommand { get; }

    /// <summary>
    /// Gets the command that takes the catalog back from everybody, after asking.
    /// </summary>
    public AsyncRelayCommand StopSharingCommand { get; }

    /// <summary>
    /// Gets the command that exports the catalog as a list file.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// Gets the command that moves the catalog up.
    /// </summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>
    /// Gets the command that moves the catalog down.
    /// </summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Gets the command that deletes the catalog, or leaves it when it is somebody else's, once confirmed.
    /// </summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Re-reads the catalog — after it was renamed, edited or shared.
    /// </summary>
    public void Refresh()
    {
        Name = Entry.List.Name;
        OnPropertyChanged(nameof(ItemCountText));

        ListSharing sharing = Entry.Sharing;
        IsOwner = sharing.IsOwner;
        CanStopSharing = sharing.IsOwner && sharing.IsShared;
        HasSharingText = SharingText.Length > 0;
        OnPropertyChanged(nameof(SharingText));
    }

    /// <summary>
    /// Says how many items a catalog holds: "1 item", "84 items".
    /// </summary>
    /// <param name="catalog">The catalog.</param>
    /// <returns>The count, in words.</returns>
    internal static string FormatItemCount(TaskList catalog)
        => Strings.ItemCount(ListProgress.Of(catalog).Total);
}
