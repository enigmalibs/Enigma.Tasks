using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One catalog on the catalogs page, and the list that can be started from it.
/// </summary>
public sealed class CatalogCardViewModel : CardViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The catalog this card stands for.</param>
    /// <param name="page">The page it is on, which does the work.</param>
    /// <param name="startList">Picks a new list's items in the catalog.</param>
    public CatalogCardViewModel(WorkspaceEntry entry, OverviewPageViewModel page, Action startList)
        : base(entry, page)
    {
        ArgumentNullException.ThrowIfNull(startList);
        NewListCommand = new RelayCommand(startList);
    }

    /// <inheritdoc />
    public override string ActionsLabel => Strings.CatalogActions;

    /// <inheritdoc />
    public override RelayCommand NewListCommand { get; }
}
