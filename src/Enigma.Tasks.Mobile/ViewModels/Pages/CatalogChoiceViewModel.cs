using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One catalog's card in the chooser: its name and item count; a tap picks from it.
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
        ChooseCommand = new AsyncRelayCommand(() => session.ChooseAsync(Entry));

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
    /// Gets the command that picks items from this catalog.
    /// </summary>
    public AsyncRelayCommand ChooseCommand { get; }

    /// <summary>
    /// Re-reads the name and the item count from the catalog.
    /// </summary>
    public void Refresh()
    {
        Name = Entry.List.Name;
        ItemCountText = CatalogCardViewModel.FormatItemCount(Entry.List);
    }
}
