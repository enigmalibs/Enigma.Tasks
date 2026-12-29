using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One list on the Lists page: how far through it the user is, and the catalog it can become.
/// </summary>
public sealed class ListCardViewModel : CardViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The list this card shows.</param>
    /// <param name="page">The page whose commands the card's own commands run.</param>
    /// <param name="saveAsCatalog">Copies the list into a new catalog.</param>
    public ListCardViewModel(WorkspaceEntry entry, OverviewPageViewModel page, Func<CancellationToken, Task> saveAsCatalog)
        : base(entry, page)
    {
        ArgumentNullException.ThrowIfNull(saveAsCatalog);
        SaveAsCatalogCommand = new AsyncRelayCommand(saveAsCatalog);
    }

    /// <inheritdoc />
    public override string DetailText
        => string.Create(CultureInfo.CurrentCulture, $"{Progress.Done} / {Progress.Total}");

    /// <inheritdoc />
    public override bool CanTick => true;

    /// <inheritdoc />
    public override AsyncRelayCommand SaveAsCatalogCommand { get; }
}
