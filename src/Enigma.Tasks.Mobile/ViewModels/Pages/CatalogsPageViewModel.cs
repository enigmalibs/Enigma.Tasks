using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Catalogs page: every catalog on the phone, with how many items it holds.
/// </summary>
public sealed class CatalogsPageViewModel : OverviewPageViewModel
{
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
        : base(catalogs, actions, dialogs, navigation)
        => Sync();

    /// <inheritdoc />
    public override string Title => Strings.CatalogsHeader;

    /// <inheritdoc />
    public override PhosphorIcon Icon => PhosphorIcon.Books;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.NoCatalogsTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.NoCatalogsHint;

    /// <inheritdoc />
    public override string NewLabel => Strings.NewCatalog;

    /// <inheritdoc />
    public override string ImportLabel => Strings.ImportCatalogs;

    /// <inheritdoc />
    protected override string RenameTitle => Strings.RenameCatalogTitle;

    /// <inheritdoc />
    protected override string NamePlaceholder => Strings.CatalogNamePlaceholder;

    /// <inheritdoc />
    protected override string DeleteMessage => Strings.DeleteCatalogMessage;

    /// <inheritdoc />
    protected override ShellPage OpenedPage => ShellPage.Catalog;

    /// <inheritdoc />
    protected override CardViewModel CreateCard(WorkspaceEntry entry) => new CatalogCardViewModel(entry, this);
}
