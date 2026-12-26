using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One catalog's card in the chooser: its name, its item count and who shared it; a tap picks from it.
/// </summary>
public sealed class CatalogChoiceViewModel : ObservableObject
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The catalog this card shows.</param>
    /// <param name="session">The pick session a tap moves on.</param>
    public CatalogChoiceViewModel(WorkspaceEntry entry, IPickSession session)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(session);

        Entry = entry;
        ChooseCommand = new AsyncRelayCommand(token => session.ChooseAsync(Entry, token));

        Refresh();
    }

    /// <summary>
    /// Gets the catalog this card shows.
    /// </summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>
    /// Gets the catalog's name.
    /// </summary>
    public string Name { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets how many items the catalog holds, in words.
    /// </summary>
    public string ItemCountText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets who shared the catalog; empty for one's own. Two people may each have a "Holidays".
    /// </summary>
    public string SharedByText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the catalog is somebody else's.
    /// </summary>
    public bool HasSharedByText { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the command that picks items from this catalog.
    /// </summary>
    public AsyncRelayCommand ChooseCommand { get; }

    /// <summary>
    /// Re-reads the name, the item count and who shared it from the catalog.
    /// </summary>
    public void Refresh()
    {
        Name = Entry.List.Name;
        ItemCountText = CatalogCardViewModel.FormatItemCount(Entry.List);
        SharedByText = Entry.Sharing.IsOwner ? string.Empty : CardViewModel.FormatSharing(Entry.Sharing);
        HasSharedByText = SharedByText.Length > 0;
    }
}
