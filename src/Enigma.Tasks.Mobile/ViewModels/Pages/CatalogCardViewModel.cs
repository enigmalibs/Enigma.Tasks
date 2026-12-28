using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Resources;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One catalog on the Catalogs page: how many items it holds, as there is nothing to tick in it.
/// </summary>
public sealed class CatalogCardViewModel : CardViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The catalog this card shows.</param>
    /// <param name="page">The page whose commands the card's own commands run.</param>
    public CatalogCardViewModel(WorkspaceEntry entry, OverviewPageViewModel page)
        : base(entry, page)
    {
    }

    /// <inheritdoc />
    public override string DetailText => FormatItemCount(Entry.List);

    /// <summary>
    /// Says how many items a catalog holds: "1 item", "84 items".
    /// </summary>
    /// <param name="catalog">The catalog.</param>
    /// <returns>The count, in words.</returns>
    internal static string FormatItemCount(TaskList catalog)
        => Strings.ItemCount(ListProgress.Of(catalog).Total);
}
