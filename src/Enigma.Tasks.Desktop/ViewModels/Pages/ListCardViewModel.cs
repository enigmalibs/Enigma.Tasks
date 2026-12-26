using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One list on the library page: how far through it one is, and the catalog it can become.
/// </summary>
public sealed class ListCardViewModel : CardViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The list this card stands for.</param>
    /// <param name="page">The page it is on, which does the work.</param>
    /// <param name="saveAsCatalog">Copies the list into a new catalog.</param>
    public ListCardViewModel(WorkspaceEntry entry, OverviewPageViewModel page, Func<CancellationToken, Task> saveAsCatalog)
        : base(entry, page)
    {
        ArgumentNullException.ThrowIfNull(saveAsCatalog);
        SaveAsCatalogCommand = new AsyncRelayCommand(saveAsCatalog);
    }

    /// <inheritdoc />
    public override string ActionsLabel => Strings.ListActions;

    /// <inheritdoc />
    public override bool CanTick => true;

    /// <inheritdoc />
    public override AsyncRelayCommand SaveAsCatalogCommand { get; }
}
