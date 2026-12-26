using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the catalog editor: the open catalog, always in the editing layout, as there is nothing to tick in it.
/// </summary>
public sealed class CatalogPageViewModel : ListPageViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">Which catalog is open.</param>
    /// <param name="editor">Every change of the open catalog, Undo included.</param>
    /// <param name="actions">Renames and exports the whole catalog.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="settings">Remembers which categories are folded.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public CatalogPageViewModel(
        IActiveCatalogService catalogs,
        ICatalogEditor editor,
        ICatalogActions actions,
        IDialogService dialogs,
        ISettingsService settings,
        BackgroundTasks background)
        : base(catalogs, editor, actions, dialogs, settings, background)
        => Open();

    /// <inheritdoc />
    public override bool CanTick => false;

    /// <inheritdoc />
    public override string RenameLabel => Strings.RenameCatalogTitle;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.EmptyCatalogTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.EmptyCatalogHint;

    /// <inheritdoc />
    protected override string NamePlaceholder => Strings.CatalogNamePlaceholder;
}
